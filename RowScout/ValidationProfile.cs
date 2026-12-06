/*
 * Jerald Bradley | RowScout | Week 4 Database Implementation
 *
 * Owns a named collection of validation rules and controls profile edits.
 */
namespace RowScout;

// Composition: the private list belongs to this profile.
public class ValidationProfile
{
    private readonly List<ValidationRule> rules = new();
    public int? Id { get; }
    public string Name { get; private set; }
    public IReadOnlyList<ValidationRule> Rules => rules.AsReadOnly();

    public ValidationProfile(string name, int? id = null)
    {
        if (id <= 0) throw new ArgumentException("An assigned ID must be positive.");
        Id = id;
        Name = ValidateName(name);
    }

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Enter a profile name.");
        return name.Trim();
    }

    public void Rename(string name) => Name = ValidateName(name);
    public void AddRule(ValidationRule rule) => rules.Add(rule ?? throw new ArgumentNullException(nameof(rule)));

    // Validate before assignment so an unsuccessful edit preserves the old rule.
    public void ReplaceRuleAt(int index, ValidationRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        rules[index] = rule;
    }

    public void RemoveRuleAt(int index) => rules.RemoveAt(index);
}
