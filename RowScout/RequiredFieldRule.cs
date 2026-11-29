// Jerald Bradley | RowScout | Week 3 Class Implementation
namespace RowScout;

public class RequiredFieldRule : ValidationRule
{
    public RequiredFieldRule(string columnName) : base(columnName) { }

    public override IEnumerable<ValidationIssue> Evaluate(IReadOnlyList<string> values)
    {
        for (int i = 0; i < values.Count; i++)
            if (string.IsNullOrWhiteSpace(values[i]))
                yield return new ValidationIssue(i + 1, ColumnName, "Required value is missing.");
    }
}
