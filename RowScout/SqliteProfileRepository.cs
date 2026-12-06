/*
 * Jerald Bradley | RowScout | Week 4 Database Implementation
 *
 * Implements IProfileRepository with a local SQLite database.
 * Saves profiles and their owned validation rules using parameterized
 * SQL and transactions. Rebuilds each rule subclass when loading data.
 */
using System.Globalization;
using Microsoft.Data.Sqlite;

namespace RowScout;

public class SqliteProfileRepository : IProfileRepository
{
    // Keep the connection settings fixed for this repository instance.
    private readonly string connectionString;

    // Configure the repository and create its database tables if needed.
    public SqliteProfileRepository(string connectionString)
    {
        // Enable foreign keys on every connection so rules must belong
        // to an existing profile and are removed when that profile is deleted.
        var builder = new SqliteConnectionStringBuilder(connectionString)
        {
            ForeignKeys = true
        };

        this.connectionString = builder.ToString();
        InitializeDatabase();
    }

    // Open a connection for the calling method, which disposes it with using.
    private SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(connectionString);

        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            // If opening fails, release the connection before passing
            // the original exception back to the caller.
            connection.Dispose();
            throw;
        }
    }

    // Create the profile and rule tables together in one transaction.
    private void InitializeDatabase()
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();

        // Explicitly associate this command with the active transaction.
        command.Transaction = transaction;

        // IF NOT EXISTS supports repeated application starts.
        // CHECK constraints enforce required names and valid rule settings.
        // The index helps SQLite find rules belonging to a selected profile.
        command.CommandText = """
            create table if not exists validation_profiles (
                profile_id integer primary key autoincrement,
                name text not null check (length(trim(name)) > 0)
            );

            create table if not exists validation_rules (
                rule_id integer primary key autoincrement,
                profile_id integer not null,
                rule_type text not null check (rule_type in ('required', 'unique', 'numeric_range')),
                column_name text not null check (length(trim(column_name)) > 0),
                minimum_value text,
                maximum_value text,
                foreign key (profile_id) references validation_profiles(profile_id) on delete cascade,
                check (
                    (rule_type = 'numeric_range' and minimum_value is not null and maximum_value is not null)
                    or (rule_type in ('required', 'unique') and minimum_value is null and maximum_value is null)
                )
            );

            create index if not exists ix_validation_rules_profile
                on validation_rules(profile_id);
            """;

        // ExecuteNonQuery runs SQL that does not return a result table.
        command.ExecuteNonQuery();
        transaction.Commit();
    }

    // Insert a new profile and all of its rules, then return its generated ID.
    public int Create(ValidationProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();

        command.Transaction = transaction;
        command.CommandText = """
            insert into validation_profiles (name) values ($name);
            select last_insert_rowid();
            """;

        // Parameters pass user input as data, keeping it separate from SQL.
        command.Parameters.AddWithValue("$name", profile.Name);

        // ExecuteScalar retrieves the ID generated on this connection.
        // Converting to Int32 throws if the ID exceeds the supported range.
        int id = checked(
            Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture));

        InsertRules(connection, transaction, id, profile.Rules);

        // Save only after both the profile and its rules succeed.
        // Disposing an uncommitted transaction rolls back its changes.
        transaction.Commit();
        return id;
    }

    // Retrieve one profile with its rules, or return null when its ID is absent.
    public ValidationProfile? Find(int id)
    {
        using var connection = OpenConnection();

        // A deferred transaction begins database work when needed.
        // Using one transaction keeps the profile and rules in one snapshot.
        using var transaction = connection.BeginTransaction(deferred: true);
        using var command = connection.CreateCommand();

        command.Transaction = transaction;
        command.CommandText =
            "select name from validation_profiles where profile_id = $id;";
        command.Parameters.AddWithValue("$id", id);

        object? name = command.ExecuteScalar();

        if (name is null)
            return null;

        // Reconstruct the profile first, then attach its saved rule objects.
        var profile = new ValidationProfile((string)name, id);
        LoadRules(connection, transaction, profile);

        transaction.Commit();
        return profile;
    }

    // Retrieve all profiles in ID order, including their validation rules.
    public IReadOnlyList<ValidationProfile> List()
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction(deferred: true);

        var profiles = new List<ValidationProfile>();

        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText =
                "select profile_id, name from validation_profiles order by profile_id;";

            using var reader = command.ExecuteReader();

            // Read advances through the results one row at a time.
            // Column positions match the order of fields in the SELECT.
            while (reader.Read())
            {
                profiles.Add(
                    new ValidationProfile(reader.GetString(1), reader.GetInt32(0)));
            }
        }

        // The first reader is closed before fetching rules for each profile.
        foreach (var profile in profiles)
            LoadRules(connection, transaction, profile);

        transaction.Commit();
        return profiles.AsReadOnly();
    }

    // Save an existing profile's name and complete edited rule collection.
    public void Update(ValidationProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        // A new, unsaved profile has a null ID and cannot be updated.
        if (profile.Id is not int id)
            throw new ArgumentException("Save the profile before updating it.");

        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();

        command.Transaction = transaction;
        command.CommandText =
            "update validation_profiles set name = $name where profile_id = $id;";
        command.Parameters.AddWithValue("$name", profile.Name);
        command.Parameters.AddWithValue("$id", id);

        // Exactly one profile should match the supplied primary key.
        if (command.ExecuteNonQuery() != 1)
            throw new ArgumentException("Profile does not exist.");

        // Reuse the command with a new statement and parameter collection.
        // Remove the previous rules before inserting the edited list.
        command.Parameters.Clear();
        command.CommandText =
            "delete from validation_rules where profile_id = $id;";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();

        // Reinserting in list order preserves the displayed rule order.
        // A failure rolls back the name change, deletion, and new inserts.
        InsertRules(connection, transaction, id, profile.Rules);
        transaction.Commit();
    }

    // Delete a profile and let the foreign key remove its owned rules.
    public void Delete(int id)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();

        command.CommandText =
            "delete from validation_profiles where profile_id = $id;";
        command.Parameters.AddWithValue("$id", id);

        if (command.ExecuteNonQuery() != 1)
            throw new ArgumentException("Profile does not exist.");

        // ON DELETE CASCADE removes associated rules in the same operation.
    }

    // Save rule objects using the caller's connection and transaction.
    private static void InsertRules(
        SqliteConnection connection,
        SqliteTransaction transaction,
        int profileId,
        IReadOnlyList<ValidationRule> rules)
    {
        foreach (var rule in rules)
        {
            // Translate the runtime class into a stored type label.
            // LoadRules uses these labels to reconstruct the rule subclasses.
            string type = rule switch
            {
                RequiredFieldRule => "required",
                UniqueValueRule => "unique",
                NumericRangeRule => "numeric_range",
                _ => throw new ArgumentException(
                    "This validation rule type cannot be saved.")
            };

            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                insert into validation_rules
                    (profile_id, rule_type, column_name, minimum_value, maximum_value)
                values ($profile, $type, $column, $minimum, $maximum);
                """;

            command.Parameters.AddWithValue("$profile", profileId);
            command.Parameters.AddWithValue("$type", type);
            command.Parameters.AddWithValue("$column", rule.ColumnName);

            // DBNull.Value represents SQL NULL for rules without bounds.
            object minimum = DBNull.Value;
            object maximum = DBNull.Value;

            if (rule is NumericRangeRule range)
            {
                // Store decimal bounds as text to preserve their exact values.
                // InvariantCulture keeps formatting consistent across computers.
                minimum = range.Minimum.ToString(CultureInfo.InvariantCulture);
                maximum = range.Maximum.ToString(CultureInfo.InvariantCulture);
            }

            command.Parameters.AddWithValue("$minimum", minimum);
            command.Parameters.AddWithValue("$maximum", maximum);
            command.ExecuteNonQuery();
        }
    }

    // Rebuild the rule objects owned by a profile loaded from the database.
    private static void LoadRules(
        SqliteConnection connection,
        SqliteTransaction transaction,
        ValidationProfile profile)
    {
        using var command = connection.CreateCommand();

        command.Transaction = transaction;
        command.CommandText = """
            select rule_type, column_name, minimum_value, maximum_value
            from validation_rules where profile_id = $id order by rule_id;
            """;

        command.Parameters.AddWithValue("$id", profile.Id!.Value);

        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            string column = reader.GetString(1);

            // Construct the derived class identified by the stored label.
            // The ValidationRule reference can hold any supported subclass.
            ValidationRule rule = reader.GetString(0) switch
            {
                "required" => new RequiredFieldRule(column),
                "unique" => new UniqueValueRule(column),
                "numeric_range" => new NumericRangeRule(
                    column,
                    ReadBound(reader, 2),
                    ReadBound(reader, 3)),
                _ => throw new InvalidDataException(
                    "The database contains an unsupported rule type.")
            };

            profile.AddRule(rule);
        }
    }

    // Convert a stored numeric bound back into a C# decimal.
    // ordinal identifies the bound's column position in the query results.
    private static decimal ReadBound(SqliteDataReader reader, int ordinal)
    {
        if (reader.IsDBNull(ordinal) ||
            !decimal.TryParse(
                reader.GetString(ordinal),
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out decimal bound))
        {
            throw new InvalidDataException(
                "The database contains an invalid numeric rule bound.");
        }

        return bound;
    }
}