/*
 * Jerald Bradley | RowScout | Week 4 Database Implementation
 *
 * Main entry point for RowScout Phase 2.
 * Opens the local SQLite profile repository and starts the terminal menu.
 * Displays the database path so the user can locate the saved file.
 */
using Microsoft.Data.Sqlite;

namespace RowScout;

public static class Program
{
    // Main runs when the application starts.
    // args contains any command-line arguments supplied by the user.
    public static void Main(string[] args)
    {
        try
        {
            // Use the first argument as the database path when provided.
            // Otherwise, use rowscout.db in the current working directory.
            // GetFullPath resolves the location to an absolute path.
            string databasePath = Path.GetFullPath(
                args.Length > 0 ? args[0] : "rowscout.db");

            // Build a connection string that safely handles special
            // characters in the database path.
            var connectionString = new SqliteConnectionStringBuilder
            {
                DataSource = databasePath
            }.ToString();

            // The constructor initializes the database tables if needed.
            // Referencing the repository through its interface lets ConsoleApp
            // work with any implementation of the same storage contract.
            IProfileRepository repository =
                new SqliteProfileRepository(connectionString);

            Console.WriteLine($"Database: {databasePath}");

            // Supply the repository and scanner through constructor injection,
            // then start the interactive menu.
            new ConsoleApp(repository, new CsvScanner()).Run();
        }
        catch (Exception exception) when (
            exception is SqliteException ||
            exception is IOException ||
            exception is UnauthorizedAccessException ||
            exception is ArgumentException)
        {
            // Report expected startup failures, such as an invalid path
            // or insufficient permission to open the database.
            Console.Error.WriteLine(
                $"Unable to start RowScout: {exception.Message}");

            // A nonzero exit code tells the terminal that execution failed.
            Environment.ExitCode = 1;
        }
    }
