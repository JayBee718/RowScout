/*
 * Jerald Bradley | RowScout | Week 4 Database Implementation
 *
 * Reads a CSV file and checks its structure before applying validation rules.
 * Demonstrates polymorphism by evaluating each rule through ValidationRule.
 * Returns the record count and issues, or throws a readable processing error.
 */
using Microsoft.VisualBasic.FileIO;

namespace RowScout;

public class CsvScanner
{
    // Return a named tuple containing the number of data records
    // and a read-only collection of validation issues.
    public (int RecordsChecked, IReadOnlyList<ValidationIssue> Issues) Scan(
        string path,
        ValidationProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        // TextFieldParser handles CSV features such as quoted commas
        // and multiline fields. The using declaration disposes it on exit,
        // including when an exception interrupts the scan.
        using var parser = new TextFieldParser(path);
        parser.TextFieldType = FieldType.Delimited;
        parser.SetDelimiters(",");
        parser.HasFieldsEnclosedInQuotes = true;

        // Preserve field whitespace here so individual rules can decide
        // how to handle it during validation.
        parser.TrimWhiteSpace = false;

        var rows = new List<string[]>();
        string[] header;

        try
        {
            // Treat the first record as the column headers.
            // ReadFields returns null when no record is available.
            header = parser.ReadFields()
                ?? throw new InvalidDataException("The CSV is empty.");

            header = header.Select(value => value.Trim()).ToArray();

            // Reject blank or duplicate headers because validation rules
            // need an unambiguous column name. Ordinal comparison is case-sensitive.
            if (header.Any(string.IsNullOrWhiteSpace) ||
                header.Distinct(StringComparer.Ordinal).Count() != header.Length)
            {
                throw new InvalidDataException("Headers must be nonempty and unique.");
            }

            // Confirm that every configured rule can find its target column
            // before reading and validating the remaining records.
            foreach (var rule in profile.Rules)
            {
                if (!header.Contains(rule.ColumnName, StringComparer.Ordinal))
                {
                    throw new InvalidDataException(
                        $"Missing column: {rule.ColumnName}. Column names are case-sensitive.");
                }
            }

            while (!parser.EndOfData)
            {
                string[] row = parser.ReadFields()!;

                // Every record must match the header's field count.
                // Data record numbering starts at 1 after the header.
                if (row.Length != header.Length)
                {
                    throw new InvalidDataException(
                        $"Record {rows.Count + 1} has {row.Length} fields; expected {header.Length}.");
                }

                rows.Add(row);
            }
        }
        catch (MalformedLineException exception)
        {
            // Convert a parser error into a message the console menu can show.
            // Preserve the original exception for troubleshooting.
            throw new InvalidDataException(
                $"Malformed CSV near physical line {parser.ErrorLineNumber}. Check quotation marks.",
                exception);
        }

        // Validate only after the entire file has been parsed successfully.
        // A structural error therefore prevents a partial validation report.
        // Blank physical lines are ignored by TextFieldParser.
        var issues = new List<ValidationIssue>();

        foreach (ValidationRule rule in profile.Rules)
        {
            // Find the target column and collect its values in record order.
            // This order lets each rule report the correct data record number.
            int column = Array.IndexOf(header, rule.ColumnName);
            var values = rows.Select(row => row[column]).ToList();

            // Runtime dispatch selects the derived rule's Evaluate method,
            // demonstrating polymorphism through the abstract base type.
            issues.AddRange(rule.Evaluate(values));
        }

        // Expose the results through a read-only collection so callers
        // cannot add or remove issues from this report.
        return (rows.Count, issues.AsReadOnly());
    }
}