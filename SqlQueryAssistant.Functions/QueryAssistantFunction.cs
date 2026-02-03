using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using SqlQueryAssistant.Common.Models;
using SqlQueryAssistant.Common.Services;

namespace SqlQueryAssistant.Functions;

public class QueryAssistantFunction
{
    private readonly ILogger<QueryAssistantFunction> _logger;
    private readonly SchemaRetrievalService _schemaRetrievalService;
    private readonly SqlExecutorService _sqlExecutorService;
    private readonly SchemaService _schemaService;
    private readonly VectorStorageService _vectorStorageService;
    private readonly SearchIndexService _searchIndexService;

    public QueryAssistantFunction(
        ILogger<QueryAssistantFunction> logger,
        SchemaRetrievalService schemaRetrievalService,
        SqlExecutorService sqlExecutorService,
        SchemaService schemaService,
        VectorStorageService vectorStorageService,
        SearchIndexService searchIndexService)
    {
        _logger = logger;
        _schemaRetrievalService = schemaRetrievalService;
        _sqlExecutorService = sqlExecutorService;
        _schemaService = schemaService;
        _vectorStorageService = vectorStorageService;
        _searchIndexService = searchIndexService;
    }

    [Function("QueryAssistant")]
    public async Task<IActionResult> QueryAsync(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "query-assistant")] HttpRequest req)
    {
        _logger.LogInformation("Received a request to Query Assistant.");

        try
        {
            string requestBody = await new StreamReader(req.Body).ReadToEndAsync();
            var userQuery = JsonConvert.DeserializeObject<UserQuery>(requestBody);

            if (userQuery == null || string.IsNullOrWhiteSpace(userQuery.Query))
            {
                return new BadRequestObjectResult(new { error = "Query is required." });
            }

            // Get relevant schemas and generate SQL query
            var generatedSqlQuery = await _schemaRetrievalService.GenerateSqlQueryWithContextAsync(userQuery.Query);

            _logger.LogInformation("Generated SQL Query: {SqlQuery}", generatedSqlQuery);

            // Execute the query
            var results = await _sqlExecutorService.ExecuteQueryAsync(generatedSqlQuery);

            // Analyze results and generate intelligent insights
            var analysis = await _schemaRetrievalService.AnalyzeResultsAsync(
                userQuery.Query,
                generatedSqlQuery,
                results);

            _logger.LogInformation("Generated analysis for query results.");

            return new OkObjectResult(new
            {
                query = userQuery.Query,
                analysis = analysis,
                generatedSql = generatedSqlQuery,
                results = results,
                rowCount = results.Count
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing query assistant request");
            return new ObjectResult(new { error = ex.Message })
            {
                StatusCode = StatusCodes.Status500InternalServerError
            };
        }
    }

    [Function("SchemaTraining")]
    public async Task<IActionResult> TrainSchemaAsync(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "schema-training")] HttpRequest req)
    {
        _logger.LogInformation("Received a request to train schema.");

        try
        {
            var schemas = await _schemaService.GetDatabaseSchemaAsync();

            _logger.LogInformation("Retrieved {Count} table schemas from database.", schemas.Count);

            await _vectorStorageService.StoreSchemaInVectorDbAsync(schemas);

            _logger.LogInformation("Schema training completed. Stored {Count} schemas.", schemas.Count);

            return new OkObjectResult(new
            {
                message = "Schema training completed successfully.",
                tablesProcessed = schemas.Count,
                tables = schemas.Select(s => $"{s.SchemaName}.{s.TableName}").ToList()
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during schema training");
            return new ObjectResult(new { error = ex.Message })
            {
                StatusCode = StatusCodes.Status500InternalServerError
            };
        }
    }

    [Function("CreateSearchIndex")]
    public async Task<IActionResult> CreateSearchIndexAsync(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "create-index")] HttpRequest req)
    {
        _logger.LogInformation("Received a request to create search index.");

        try
        {
            var wasCreated = await _searchIndexService.CreateIndexIfNotExistsAsync();

            if (wasCreated)
            {
                _logger.LogInformation("Search index created successfully.");
                return new OkObjectResult(new { message = "Search index created successfully." });
            }
            else
            {
                _logger.LogInformation("Search index already exists.");
                return new OkObjectResult(new { message = "Search index already exists." });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating search index");
            return new ObjectResult(new { error = ex.Message })
            {
                StatusCode = StatusCodes.Status500InternalServerError
            };
        }
    }
}