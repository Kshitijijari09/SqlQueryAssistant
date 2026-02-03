using Azure;
using Azure.AI.OpenAI;
using OpenAI.Chat;
using SqlQueryAssistant.Common.Helpers;
using SqlQueryAssistant.Common.Models;
using System.Text.Json;

namespace SqlQueryAssistant.Common.Services;

public class SchemaRetrievalService
{
    private readonly VectorStorageService _vectorStorageService;
    private readonly ChatClient _chatClient;

    public SchemaRetrievalService(
        VectorStorageService vectorStorageService,
        string openAiEndpoint,
        string openAiApiKey,
        string completionDeploymentName)
    {
        _vectorStorageService = vectorStorageService;
        var azureClient = new AzureOpenAIClient(new Uri(openAiEndpoint), new AzureKeyCredential(openAiApiKey));
        _chatClient = azureClient.GetChatClient(completionDeploymentName);
    }

    public async Task<TableSchema?> GetRelevantSchemaAsync(string userQuery)
    {
        var schemaDocument = await _vectorStorageService.GetMostRelevantSchemaAsync(userQuery);

        if (schemaDocument == null)
        {
            return null;
        }

        return SchemaConverter.ConvertStringToSchema(schemaDocument.Description);
    }

    public async Task<List<TableSchema>> GetRelevantSchemasAsync(string userQuery, int topK = 3)
    {
        var schemaDocuments = await _vectorStorageService.SearchSimilarSchemasAsync(userQuery, topK);

        return schemaDocuments
            .Select(doc => SchemaConverter.ConvertStringToSchema(doc.Description))
            .ToList();
    }

    public async Task<string> GenerateSqlQueryAsync(string userQuery, List<TableSchema> schemas)
    {
        var schemaContext = string.Join("\n\n", schemas.Select(s => s.ToString()));

        var systemPrompt = @"You are a SQL query generation assistant. Your task is to generate valid T-SQL queries based on the user's natural language request and the provided database schema.

Rules:
1. Only use tables and columns that exist in the provided schema
2. Generate safe, read-only SELECT queries unless explicitly asked for modifications
3. Use proper SQL Server T-SQL syntax
4. Include appropriate JOINs when multiple tables are needed
5. Return ONLY the SQL query without any explanation or markdown formatting
6. When asked about errors or issues, include relevant details like error messages, timestamps, and contextual information
7. Order results by most recent first when dealing with logs or time-based data";

        var userPrompt = $@"Database Schema:
{schemaContext}

User Request: {userQuery}

Generate the SQL query:";

        var messages = new List<ChatMessage>
        {
            new SystemChatMessage(systemPrompt),
            new UserChatMessage(userPrompt)
        };

        var response = await _chatClient.CompleteChatAsync(messages);
        var sqlQuery = response.Value.Content[0].Text.Trim();

        // Remove markdown code blocks if present
        if (sqlQuery.StartsWith("```sql", StringComparison.OrdinalIgnoreCase))
        {
            sqlQuery = sqlQuery.Substring(6);
        }
        else if (sqlQuery.StartsWith("```"))
        {
            sqlQuery = sqlQuery.Substring(3);
        }

        if (sqlQuery.EndsWith("```"))
        {
            sqlQuery = sqlQuery.Substring(0, sqlQuery.Length - 3);
        }

        return sqlQuery.Trim();
    }

    public async Task<string> GenerateSqlQueryWithContextAsync(string userQuery)
    {
        var schemas = await GetRelevantSchemasAsync(userQuery);

        if (!schemas.Any())
        {
            throw new InvalidOperationException("No relevant schema found for the query.");
        }

        return await GenerateSqlQueryAsync(userQuery, schemas);
    }

    /// <summary>
    /// Analyzes query results and provides intelligent insights, especially for error analysis.
    /// </summary>
    public async Task<string> AnalyzeResultsAsync(
        string userQuery,
        string generatedSql,
        List<Dictionary<string, object>> results)
    {
        var systemPrompt = @"You are an expert data analyst and debugging assistant. Your task is to analyze query results and provide actionable insights.

When analyzing error logs or issues:
1. **Identify Patterns**: Look for common error messages, repeated failures, or trends
2. **Root Cause Analysis**: Based on error messages and context, suggest likely root causes
3. **Group Similar Issues**: Categorize errors by type or cause
4. **Provide Recommendations**: Suggest fixes or next steps for investigation
5. **Highlight Critical Issues**: Flag any severe or recurring problems

When analyzing general data:
1. Summarize key findings clearly
2. Highlight notable patterns or anomalies
3. Provide context for the numbers

Format your response in a clear, structured way using:
- **Bold** for important findings
- Bullet points for lists
- Brief explanations that are easy to understand";

        // Limit results to avoid token limits
        var limitedResults = results.Take(25).ToList();
        var resultsJson = JsonSerializer.Serialize(limitedResults, new JsonSerializerOptions
        {
            WriteIndented = true
        });

        var userPrompt = $@"User's Question: {userQuery}

SQL Query Executed:
{generatedSql}

Query Results ({results.Count} total rows, showing up to 25):
{resultsJson}

Please analyze these results and provide:
1. A direct answer to the user's question
2. Key insights or patterns you notice
3. If these are error logs, identify the root causes and suggest solutions
4. Any recommendations for next steps";

        var messages = new List<ChatMessage>
        {
            new SystemChatMessage(systemPrompt),
            new UserChatMessage(userPrompt)
        };

        var response = await _chatClient.CompleteChatAsync(messages);
        return response.Value.Content[0].Text.Trim();
    }
}