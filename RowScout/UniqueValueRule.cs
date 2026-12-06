/*
 * Jerald Bradley | RowScout | Week 4 Database Implementation
 *
 * Flags repeated nonblank values using trimmed, case-sensitive comparison.
 */
namespace RowScout;

public class UniqueValueRule : ValidationRule
{
    public UniqueValueRule(string columnName) : base(columnName) { }

    public override IEnumerable<ValidationIssue> Evaluate(IReadOnlyList<string> values)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < values.Count; i++)
        {
            string value = values[i].Trim();
            // RequiredFieldRule is responsible for empty values.
            if (value.Length > 0 && !seen.Add(value))
                yield return new ValidationIssue(i + 1, ColumnName, $"Duplicate value {value}.");
        }
    }
}
