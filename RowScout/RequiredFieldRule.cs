/*
 * Jerald Bradley | RowScout | Week 4 Database Implementation
 *
 * Checks a configured CSV column for missing required values.
 * Inherits from ValidationRule and overrides Evaluate to report
 * empty, null, or whitespace-only values.
 */
namespace RowScout;

public class RequiredFieldRule : ValidationRule
{
    // The base constructor validates and stores the target column name.
    public RequiredFieldRule(string columnName) : base(columnName) { }

    // Provide the required-field check through the shared validation contract.
    public override IEnumerable<ValidationIssue> Evaluate(
        IReadOnlyList<string> values)
    {
        for (int i = 0; i < values.Count; i++)
        {
            // Treat spaces and other whitespace as missing content.
            if (string.IsNullOrWhiteSpace(values[i]))
            {
                // Produce each issue as the results are enumerated.
                // Add 1 because data record numbers start at 1 after the header.
                yield return new ValidationIssue(
                    i + 1,
                    ColumnName,
                    "Required value is missing.");
            }
        }
    }
}