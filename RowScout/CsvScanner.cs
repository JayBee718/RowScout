// Jerald Bradley | RowScout | Week 3 Class Implementation
using Microsoft.VisualBasic.FileIO;
namespace RowScout;

public class CsvScanner
{
    public (int RecordsChecked, IReadOnlyList<ValidationIssue> Issues) Scan(string path, ValidationProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        using var parser = new TextFieldParser(path);
        parser.TextFieldType = FieldType.Delimited;
        parser.SetDelimiters(",");
        parser.HasFieldsEnclosedInQuotes = true;
        parser.TrimWhiteSpace = false;
        var rows = new List<string[]>();
        string[] header;
        try
        {
            header = parser.ReadFields() ?? throw new InvalidDataException("The CSV is empty.");
            header = header.Select(value => value.Trim()).ToArray();
            if (header.Any(string.IsNullOrWhiteSpace) ||
                header.Distinct(StringComparer.Ordinal).Count() != header.Length)
                throw new InvalidDataException("Headers must be nonempty and unique.");
            foreach (var rule in profile.Rules)
                if (!header.Contains(rule.ColumnName, StringComparer.Ordinal))
                    throw new InvalidDataException($"Missing column: {rule.ColumnName}. Column names are case-sensitive.");
            while (!parser.EndOfData)
            {
                string[] row = parser.ReadFields()!;
                if (row.Length != header.Length)
                    throw new InvalidDataException($"Record {rows.Count + 1} has {row.Length} fields; expected {header.Length}.");
                rows.Add(row);
            }
        }
        catch (MalformedLineException exception)
        {
            throw new InvalidDataException($"Malformed CSV near physical line {parser.ErrorLineNumber}. Check quotation marks.", exception);
        }

        // Parse the entire file first. A failed parse never returns a partial report.
        // Logical records start at 1 after the header; blank physical lines are ignored.
        var issues = new List<ValidationIssue>();
        foreach (ValidationRule rule in profile.Rules)
        {
            int column = Array.IndexOf(header, rule.ColumnName);
            var values = rows.Select(row => row[column]).ToList();
            issues.AddRange(rule.Evaluate(values)); // Runtime dispatch demonstrates polymorphism.
        }
        return (rows.Count, issues.AsReadOnly());
    }
}
