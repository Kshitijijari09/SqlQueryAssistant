using System.Text;
using SqlQueryAssistant.Common.Models;

namespace SqlQueryAssistant.Common.Helpers;

public static class SchemaConverter
{
    public static string ConvertSchemaToString(TableSchema schema)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Schema: {schema.SchemaName}, Table: {schema.TableName}");
        sb.AppendLine("Columns:");
        foreach (var column in schema.Columns)
        {
            sb.AppendLine($"  - {column.ColumnName} ({column.DataType})");
        }
        return sb.ToString();
    }

    public static TableSchema ConvertStringToSchema(string schemaString)
    {
        var schema = new TableSchema();
        var lines = schemaString.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        foreach (var line in lines)
        {
            if (line.StartsWith("Schema:"))
            {
                var parts = line.Split(',');
                if (parts.Length >= 2)
                {
                    schema.SchemaName = parts[0].Replace("Schema:", "").Trim();
                    schema.TableName = parts[1].Replace("Table:", "").Trim();
                }
            }
            else if (line.Trim().StartsWith("-"))
            {
                var columnPart = line.Trim().TrimStart('-').Trim();
                var openParen = columnPart.IndexOf('(');
                var closeParen = columnPart.IndexOf(')');

                if (openParen > 0 && closeParen > openParen)
                {
                    var columnName = columnPart.Substring(0, openParen).Trim();
                    var dataType = columnPart.Substring(openParen + 1, closeParen - openParen - 1).Trim();

                    schema.Columns.Add(new ColumnSchema
                    {
                        ColumnName = columnName,
                        DataType = dataType
                    });
                }
            }
        }

        return schema;
    }

    public static string GenerateSchemaId(string schemaName, string tableName)
    {
        return $"{schemaName}_{tableName}".ToLowerInvariant().Replace(" ", "_");
    }
}
