using System.Text;

namespace SqlQueryAssistant.Common.Models;

public class TableSchema
{
    public string SchemaName { get; set; } = string.Empty;
    public string TableName { get; set; } = string.Empty;
    public List<ColumnSchema> Columns { get; set; } = new();

    public override string ToString()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Schema: {SchemaName}, Table: {TableName}");
        foreach (var column in Columns)
        {
            sb.AppendLine($"  Column: {column.ColumnName}, Type: {column.DataType}");
        }
        return sb.ToString();
    }
}
