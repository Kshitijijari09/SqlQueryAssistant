using Microsoft.Data.SqlClient;
using SqlQueryAssistant.Common.Models;

namespace SqlQueryAssistant.Common.Services;

public class SchemaService
{
    private readonly string _connectionString;
    private readonly string _databaseName;

    public SchemaService(string connectionString, string databaseName = "PaymentDB")
    {
        _connectionString = connectionString;
        _databaseName = databaseName;
    }

    public async Task<List<TableSchema>> GetDatabaseSchemaAsync()
    {
        var tables = new List<TableSchema>();

        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        var getTablesQuery = @"
            SELECT TABLE_SCHEMA, TABLE_NAME 
            FROM INFORMATION_SCHEMA.TABLES
            WHERE TABLE_CATALOG = @DatabaseName
            AND TABLE_TYPE = 'BASE TABLE'
            ORDER BY TABLE_SCHEMA, TABLE_NAME";

        using var command = new SqlCommand(getTablesQuery, connection);
        command.Parameters.AddWithValue("@DatabaseName", _databaseName);

        using var reader = await command.ExecuteReaderAsync();
        var tableInfos = new List<(string SchemaName, string TableName)>();

        while (await reader.ReadAsync())
        {
            var schemaName = reader.GetString(0);
            var tableName = reader.GetString(1);
            tableInfos.Add((schemaName, tableName));
        }

        await reader.CloseAsync();

        foreach (var (schemaName, tableName) in tableInfos)
        {
            var columns = await GetTableColumnsAsync(connection, schemaName, tableName);
            tables.Add(new TableSchema
            {
                SchemaName = schemaName,
                TableName = tableName,
                Columns = columns
            });
        }

        return tables;
    }

    private async Task<List<ColumnSchema>> GetTableColumnsAsync(SqlConnection connection, string schemaName, string tableName)
    {
        var columns = new List<ColumnSchema>();

        var columnQuery = @"
            SELECT COLUMN_NAME, DATA_TYPE 
            FROM INFORMATION_SCHEMA.COLUMNS 
            WHERE TABLE_SCHEMA = @SchemaName AND TABLE_NAME = @TableName
            ORDER BY ORDINAL_POSITION";

        using var command = new SqlCommand(columnQuery, connection);
        command.Parameters.AddWithValue("@SchemaName", schemaName);
        command.Parameters.AddWithValue("@TableName", tableName);

        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            columns.Add(new ColumnSchema
            {
                ColumnName = reader["COLUMN_NAME"]?.ToString() ?? string.Empty,
                DataType = reader["DATA_TYPE"]?.ToString() ?? string.Empty
            });
        }

        return columns;
    }
}
