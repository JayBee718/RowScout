// Jerald Bradley | RowScout | Week 3 Class Implementation
using System.Globalization;
namespace RowScout;

public class NumericRangeRule : ValidationRule
{
    public decimal Minimum { get; }
    public decimal Maximum { get; }

    public NumericRangeRule(string columnName, decimal minimum, decimal maximum) : base(columnName)
    {
        if (minimum > maximum) throw new ArgumentException("Minimum must be no greater than maximum.");
        Minimum = minimum;
        Maximum = maximum;
    }

    public override IEnumerable<ValidationIssue> Evaluate(IReadOnlyList<string> values)
    {
        for (int i = 0; i < values.Count; i++)
        {
            string value = values[i].Trim();
            if (value.Length == 0) continue;
            if (!decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal number))
                yield return new ValidationIssue(i + 1, ColumnName, "Expected a number using a decimal point.");
            else if (number < Minimum || number > Maximum)
                yield return new ValidationIssue(i + 1, ColumnName,
                    FormattableString.Invariant($"Value must be between {Minimum} and {Maximum}."));
        }
    }

    public override string ToString() =>
        FormattableString.Invariant($"{base.ToString()} [{Minimum}, {Maximum}]");
}
