/*
 * Jerald Bradley | RowScout | Week 4 Database Implementation
 *
 * Stores a record number, column name and message for terminal output.
 */
namespace RowScout;

public class ValidationIssue
{
    public int RecordNumber { get; }
    public string ColumnName { get; }
    public string Message { get; }
    public ValidationIssue(int recordNumber, string columnName, string message)
    {
        RecordNumber = recordNumber;
        ColumnName = columnName;
        Message = message;
    }
    public override string ToString() => $"Record {RecordNumber} | {ColumnName} | {Message}";
}
