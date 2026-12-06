/*
 * Jerald Bradley | RowScout | Week 4 Database Implementation
 *
 * Provides the interactive terminal menu for RowScout.
 * Handles user input, profile and rule editing, CSV scanning,
 * and the display of results and readable error messages.
 */
using System.Globalization;
using Microsoft.Data.Sqlite;

namespace RowScout;

public class ConsoleApp
{
    // Private, readonly fields keep these dependencies assigned to the
    // same objects throughout the lifetime of this ConsoleApp instance.
    private readonly IProfileRepository repository;
    private readonly CsvScanner scanner;

    // Constructor injection supplies the storage implementation and scanner.
    // Using the interface allows different repositories to serve this menu.
    public ConsoleApp(IProfileRepository repository, CsvScanner scanner)
    {
        this.repository = repository;
        this.scanner = scanner;
    }

    // Display a prompt and read one line of input.
    // A null result means the input stream has ended, so Run can exit.
    private static string Ask(string prompt)
    {
        Console.Write(prompt + " ");
        return Console.ReadLine() ?? throw new EndOfStreamException();
    }

    // TryParse checks the input before it is used as an ID or rule number.
    private static int ReadInt(string prompt)
    {
        if (!int.TryParse(Ask(prompt), out int value))
            throw new ArgumentException("Enter a whole number.");

        return value;
    }

    // Retrieve the selected profile through the repository.
    // The ?? operator throws an error when Find returns null.
    private ValidationProfile SelectProfile() =>
        repository.Find(ReadInt("Profile ID:"))
        ?? throw new ArgumentException("Profile does not exist.");

    // Construct the appropriate rule subclass from the user's selections.
    // All three subclasses can be returned through the ValidationRule type.
    private static ValidationRule ReadRule()
    {
        string type = Ask("Rule type (1 required, 2 unique, 3 numeric range):");
        string column = Ask("Column name:");

        if (type == "1")
            return new RequiredFieldRule(column);

        if (type == "2")
            return new UniqueValueRule(column);

        if (type != "3")
            throw new ArgumentException("Select rule type 1, 2 or 3.");

        // Numeric rules require bounds. InvariantCulture consistently uses
        // a decimal point, regardless of the computer's regional settings.
        if (!decimal.TryParse(
                Ask("Minimum:"),
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out var minimum) ||
            !decimal.TryParse(
                Ask("Maximum:"),
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out var maximum))
        {
            throw new ArgumentException("Enter numeric bounds using a decimal point.");
        }

        return new NumericRangeRule(column, minimum, maximum);
    }

    // Display saved profiles and their rules.
    // String interpolation uses each rule's ToString representation.
    private void ShowProfiles()
    {
        foreach (var profile in repository.List())
        {
            Console.WriteLine($"{profile.Id} | {profile.Name}");

            // Display rule numbers starting at 1 for the user.
            for (int i = 0; i < profile.Rules.Count; i++)
                Console.WriteLine($"  Rule {i + 1}: {profile.Rules[i]}");
        }
    }

    // Apply one selected edit to a profile, then save the result.
    private void EditProfile()
    {
        var profile = SelectProfile();
        string action = Ask("Edit (1 rename, 2 add rule, 3 replace rule, 4 remove rule):");

        switch (action)
        {
            case "1":
                profile.Rename(Ask("New name:"));
                break;

            case "2":
                profile.AddRule(ReadRule());
                break;

            case "3":
                // Convert the displayed rule number to a zero-based index.
                // Build the replacement rule before changing the profile.
                int replaceIndex = ReadInt("Rule number:") - 1;
                profile.ReplaceRuleAt(replaceIndex, ReadRule());
                break;

            case "4":
                profile.RemoveRuleAt(ReadInt("Rule number:") - 1);
                break;

            default:
                throw new ArgumentException("Select edit action 1 through 4.");
        }

        // The SQLite repository saves the edited name and complete rule list.
        repository.Update(profile);
        Console.WriteLine("Profile updated.");
    }

    // Keep the menu running until the user exits or the input stream ends.
    public void Run()
    {
        Console.WriteLine("Jerald Bradley | RowScout CSV Quality Inspector");
        Console.WriteLine("Phase 2: profiles and rules are saved in SQLite.");

        while (true)
        {
            try
            {
                Console.WriteLine("\n1 View profiles | 2 Create | 3 Edit | 4 Delete | 5 Scan CSV | 0 Exit");

                switch (Ask("Choice:"))
                {
                    case "0":
                        return;

                    case "1":
                        ShowProfiles();
                        break;

                    case "2":
                        // Save a new profile and display its assigned database ID.
                        // Rules can be added afterward through the Edit menu.
                        int id = repository.Create(
                            new ValidationProfile(Ask("Profile name:")));

                        Console.WriteLine($"Created profile {id}. Use Edit to add rules.");
                        break;

                    case "3":
                        EditProfile();
                        break;

                    case "4":
                        var selected = SelectProfile();

                        // Require confirmation before deleting a saved profile.
                        if (Ask($"Delete {selected.Name}? (y/n):")
                            .Equals("y", StringComparison.OrdinalIgnoreCase))
                        {
                            // A profile loaded from the repository has an ID.
                            // ! suppresses the nullable warning; Value gets the integer.
                            repository.Delete(selected.Id!.Value);
                        }
                        break;

                    case "5":
                        var profile = SelectProfile();

                        if (profile.Rules.Count == 0)
                            throw new ArgumentException("Add at least one rule before scanning.");

                        // The scanner returns a tuple containing the record count
                        // and the issues found by the profile's validation rules.
                        var report = scanner.Scan(Ask("CSV path:"), profile);

                        Console.WriteLine(
                            $"{report.RecordsChecked} records scanned. {report.Issues.Count} issues found.");

                        // ValidationIssue.ToString formats each issue for output.
                        foreach (var issue in report.Issues)
                            Console.WriteLine(issue);
                        break;

                    default:
                        Console.WriteLine("Select an option from the menu.");
                        break;
                }
            }
            catch (EndOfStreamException)
            {
                // Exit when no further terminal input is available.
                return;
            }
            catch (Exception exception) when (
                exception is ArgumentException ||
                exception is SqliteException ||
                exception is IOException ||
                exception is InvalidDataException ||
                exception is UnauthorizedAccessException)
            {
                // Show expected input, database, and file errors.
                // The loop then returns the user to the menu.
                Console.WriteLine($"Unable to complete action: {exception.Message}");
            }
        }
    }
}