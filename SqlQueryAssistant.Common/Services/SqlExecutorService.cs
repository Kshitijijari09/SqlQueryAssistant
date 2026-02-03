using Microsoft.Data.SqlClient;

namespace SqlQueryAssistant.Common.Services;

public class SqlExecutorService
{
    private readonly string _connectionString;

    public SqlExecutorService(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task<List<Dictionary<string, object?>>> ExecuteQueryAsync(string sqlQuery)
    {
        var result = new List<Dictionary<string, object?>>();

        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        using var command = new SqlCommand(sqlQuery, connection);
        command.CommandTimeout = 30;

        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var row = new Dictionary<string, object?>();
            for (int i = 0; i < reader.FieldCount; i++)
            {
                var value = reader.GetValue(i);
                row[reader.GetName(i)] = value == DBNull.Value ? null : value;
            }
            result.Add(row);
        }

        return result;
    }

    public async Task<int> ExecuteNonQueryAsync(string sqlQuery)
    {
        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        using var command = new SqlCommand(sqlQuery, connection);
        command.CommandTimeout = 30;

        return await command.ExecuteNonQueryAsync();
    }

    public async Task<object?> ExecuteScalarAsync(string sqlQuery)
    {
        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        using var command = new SqlCommand(sqlQuery, connection);
        command.CommandTimeout = 30;

        var result = await command.ExecuteScalarAsync();
        return result == DBNull.Value ? null : result;
    }
}
