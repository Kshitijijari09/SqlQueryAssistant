using Azure;
using Azure.Search.Documents;
using Azure.Search.Documents.Models;
using SqlQueryAssistant.Common.Helpers;
using SqlQueryAssistant.Common.Models;

namespace SqlQueryAssistant.Common.Services;

public class VectorStorageService
{
    private readonly SearchClient _searchClient;
    private readonly EmbeddingService _embeddingService;

    public VectorStorageService(string endpoint, string apiKey, string indexName, EmbeddingService embeddingService)
    {
        _searchClient = new SearchClient(new Uri(endpoint), indexName, new AzureKeyCredential(apiKey));
        _embeddingService = embeddingService;
    }

    public async Task StoreSchemaInVectorDbAsync(List<TableSchema> schemas)
    {
        var documents = new List<SchemaDocument>();

        foreach (var schema in schemas)
        {
            var schemaString = SchemaConverter.ConvertSchemaToString(schema);
            var embedding = await _embeddingService.GetEmbeddingAsync(schemaString);

            var document = new SchemaDocument
            {
                Id = SchemaConverter.GenerateSchemaId(schema.SchemaName, schema.TableName),
                SchemaName = schema.SchemaName,
                TableName = schema.TableName,
                Description = schemaString,
                Embedding = embedding
            };

            documents.Add(document);
        }

        // Upload in batches of 100
        const int batchSize = 100;
        for (int i = 0; i < documents.Count; i += batchSize)
        {
            var batch = documents.Skip(i).Take(batchSize).ToList();
            await _searchClient.MergeOrUploadDocumentsAsync(batch);
        }
    }

    public async Task<List<SchemaDocument>> SearchSimilarSchemasAsync(string query, int topK = 3)
    {
        var queryEmbedding = await _embeddingService.GetEmbeddingAsync(query);

        var vectorQuery = new VectorizedQuery(queryEmbedding)
        {
            KNearestNeighborsCount = topK,
            Fields = { "Embedding" }
        };

        var searchOptions = new SearchOptions
        {
            VectorSearch = new VectorSearchOptions
            {
                Queries = { vectorQuery }
            },
            Size = topK,
            Select = { "Id", "SchemaName", "TableName", "Description" }
        };

        var response = await _searchClient.SearchAsync<SchemaDocument>(null, searchOptions);
        var results = new List<SchemaDocument>();

        await foreach (var result in response.Value.GetResultsAsync())
        {
            results.Add(result.Document);
        }

        return results;
    }

    public async Task<SchemaDocument?> GetMostRelevantSchemaAsync(string query)
    {
        var results = await SearchSimilarSchemasAsync(query, 1);
        return results.FirstOrDefault();
    }
}
