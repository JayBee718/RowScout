/*
 * Jerald Bradley | RowScout | Week 4 Database Implementation
 *
 * Defines the abstract contract shared by all CSV validation rules.
 */
namespace RowScout;

// Each subclass supplies its own implementation of the same operation.
public abstract class ValidationRule
{
    public string ColumnName { get; }
    protected ValidationRule(string columnName)
    {
        if (string.IsNullOrWhiteSpace(columnName)) throw new ArgumentException("Enter a column name.");
        ColumnName = columnName.Trim();
    }

    public abstract IEnumerable<ValidationIssue> Evaluate(IReadOnlyList<string> values);
    public override string ToString() => $"{GetType().Name} on {ColumnName}";
}
