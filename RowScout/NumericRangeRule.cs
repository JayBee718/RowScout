/*
 * Jerald Bradley | RowScout | Week 4 Database Implementation
 *
 * Checks whether nonblank column values are valid numbers within
 * inclusive minimum and maximum bounds. Overrides Evaluate to
 * provide the numeric validation behavior defined by ValidationRule.
 */
using System.Globalization;

namespace RowScout;

public class NumericRangeRule : ValidationRule
{
    // Get-only properties keep the bounds fixed after construction.
    public decimal Minimum { get; }
    public decimal Maximum { get; }

    // Pass the column name to the base constructor and initialize the bounds.
    public NumericRangeRule(string columnName, decimal minimum, decimal maximum)
        : base(columnName)
    {
        // Reject a reversed range before creating a usable rule.
        if (minimum > maximum)
            throw new ArgumentException("Minimum must be no greater than maximum.");

        Minimum = minimum;
        Maximum = maximum;
    }

    // Examine each value and produce an issue when numeric validation fails.
    public override IEnumerable<ValidationIssue> Evaluate(
        IReadOnlyList<string> values)
    {
        for (int i = 0; i < values.Count; i++)
        {
            string value = values[i].Trim();

            // RequiredFieldRule handles missing values, so this rule skips blanks.
            if (value.Length == 0)
                continue;

            // TryParse checks numeric format without throwing on invalid input.
            // Float permits decimal and scientific notation; InvariantCulture
            // consistently uses a decimal point across regional settings.
            if (!decimal.TryParse(
                value,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out decimal number))
            {
                // yield return produces each issue as the results are enumerated.
                // Add 1 to convert the list index into the displayed record number.
                yield return new ValidationIssue(
                    i + 1,
                    ColumnName,
                    "Expected a number using a decimal point.");
            }
            else if (number < Minimum || number > Maximum)
            {
                // Values equal to either bound are valid because the range is inclusive.
                yield return new ValidationIssue(
                    i + 1,
                    ColumnName,
                    FormattableString.Invariant(
                        $"Value must be between {Minimum} and {Maximum}."));
            }
        }
    }

    // Extend the base rule description with its bounds for menu output.
    // Invariant formatting keeps the numeric display consistent.
    public override string ToString() =>
        FormattableString.Invariant(
            $"{base.ToString()} [{Minimum}, {Maximum}]");
}