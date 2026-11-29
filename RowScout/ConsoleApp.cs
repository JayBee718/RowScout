// Jerald Bradley | RowScout | Week 3 Class Implementation
using System.Globalization;
namespace RowScout;

public class ConsoleApp
{
    private readonly IProfileRepository repository;
    private readonly CsvScanner scanner;
    public ConsoleApp(IProfileRepository repository, CsvScanner scanner)
    {
        this.repository = repository;
        this.scanner = scanner;
    }

    private static string Ask(string prompt)
    {
        Console.Write(prompt + " ");
        return Console.ReadLine() ?? throw new EndOfStreamException();
    }

    private static int ReadInt(string prompt)
    {
        if (!int.TryParse(Ask(prompt), out int value)) throw new ArgumentException("Enter a whole number.");
        return value;
    }

    private ValidationProfile SelectProfile() =>
        repository.Find(ReadInt("Profile ID:")) ?? throw new ArgumentException("Profile does not exist.");

    private static ValidationRule ReadRule()
    {
        string type = Ask("Rule type (1 required, 2 unique, 3 numeric range):");
        string column = Ask("Column name:");
        if (type == "1") return new RequiredFieldRule(column);
        if (type == "2") return new UniqueValueRule(column);
        if (type != "3") throw new ArgumentException("Select rule type 1, 2 or 3.");
        if (!decimal.TryParse(Ask("Minimum:"), NumberStyles.Float, CultureInfo.InvariantCulture, out var minimum) ||
            !decimal.TryParse(Ask("Maximum:"), NumberStyles.Float, CultureInfo.InvariantCulture, out var maximum))
            throw new ArgumentException("Enter numeric bounds using a decimal point.");
        return new NumericRangeRule(column, minimum, maximum);
    }

    private void ShowProfiles()
    {
        foreach (var profile in repository.List())
        {
            Console.WriteLine($"{profile.Id} | {profile.Name}");
            for (int i = 0; i < profile.Rules.Count; i++)
                Console.WriteLine($"  Rule {i + 1}: {profile.Rules[i]}");
        }
    }

    private void EditProfile()
    {
        var profile = SelectProfile();
        string action = Ask("Edit (1 rename, 2 add rule, 3 replace rule, 4 remove rule):");
        switch (action)
        {
            case "1": profile.Rename(Ask("New name:")); break;
            case "2": profile.AddRule(ReadRule()); break;
            case "3":
                int replaceIndex = ReadInt("Rule number:") - 1;
                profile.ReplaceRuleAt(replaceIndex, ReadRule());
                break;
            case "4": profile.RemoveRuleAt(ReadInt("Rule number:") - 1); break;
            default: throw new ArgumentException("Select edit action 1 through 4.");
        }
        repository.Update(profile);
        Console.WriteLine("Profile updated.");
    }

    public void Run()
    {
        Console.WriteLine("Jerald Bradley | RowScout CSV Quality Inspector");
        Console.WriteLine("Week 3: profiles are stored for this session.");
        while (true)
        {
            try
            {
                Console.WriteLine("\n1 View profiles | 2 Create | 3 Edit | 4 Delete | 5 Scan CSV | 0 Exit");
                switch (Ask("Choice:"))
                {
                    case "0": return;
                    case "1": ShowProfiles(); break;
                    case "2":
                        int id = repository.Create(new ValidationProfile(Ask("Profile name:")));
                        Console.WriteLine($"Created profile {id}. Use Edit to add rules.");
                        break;
                    case "3": EditProfile(); break;
                    case "4":
                        var selected = SelectProfile();
                        if (Ask($"Delete {selected.Name}? (y/n):").Equals("y", StringComparison.OrdinalIgnoreCase))
                            repository.Delete(selected.Id!.Value);
                        break;
                    case "5":
                        var profile = SelectProfile();
                        if (profile.Rules.Count == 0) throw new ArgumentException("Add at least one rule before scanning.");
                        var report = scanner.Scan(Ask("CSV path:"), profile);
                        Console.WriteLine($"{report.RecordsChecked} records scanned. {report.Issues.Count} issues found.");
                        foreach (var issue in report.Issues) Console.WriteLine(issue);
                        break;
                    default: Console.WriteLine("Select an option from the menu."); break;
                }
            }
            catch (EndOfStreamException) { return; }
            catch (Exception exception) when (exception is ArgumentException ||
                exception is IOException || exception is InvalidDataException || exception is UnauthorizedAccessException)
            {
                Console.WriteLine($"Unable to complete action: {exception.Message}");
            }
        }
    }
}
