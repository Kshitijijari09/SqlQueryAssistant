using Azure;
using Azure.Search.Documents.Indexes;
using Azure.Search.Documents.Indexes.Models;
using SqlQueryAssistant.Common.Models;

namespace SqlQueryAssistant.Common.Services;

public class SearchIndexService
{
    private readonly SearchIndexClient _indexClient;
    private readonly string _indexName;
    private const int VectorDimensions = 3072; // text-embedding-3-large

    public SearchIndexService(string endpoint, string apiKey, string indexName)
    {
        _indexClient = new SearchIndexClient(new Uri(endpoint), new AzureKeyCredential(apiKey));
        _indexName = indexName;
    }

    public async Task<bool> CreateIndexIfNotExistsAsync()
    {
        try
        {
            await _indexClient.GetIndexAsync(_indexName);
            return false; // Index already exists
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            await CreateIndexAsync();
            return true; // Index was created
        }
    }

    public async Task CreateIndexAsync()
    {
        var vectorSearchConfig = new VectorSearch
        {
            Profiles =
            {
                new VectorSearchProfile("schema-vector-profile", "schema-hnsw-config")
            },
            Algorithms =
            {
                new HnswAlgorithmConfiguration("schema-hnsw-config")
                {
                    Parameters = new HnswParameters
                    {
                        Metric = VectorSearchAlgorithmMetric.Cosine,
                        M = 4,
                        EfConstruction = 400,
                        EfSearch = 500
                    }
                }
            }
        };

        var index = new SearchIndex(_indexName)
        {
            VectorSearch = vectorSearchConfig,
            Fields =
            {
                new SimpleField("Id", SearchFieldDataType.String) { IsKey = true, IsFilterable = true },
                new SearchableField("SchemaName") { IsFilterable = true },
                new SearchableField("TableName") { IsFilterable = true },
                new SearchableField("Description"),
                new VectorSearchField("Embedding", VectorDimensions, "schema-vector-profile")
            }
        };

        await _indexClient.CreateIndexAsync(index);
    }

    public async Task DeleteIndexAsync()
    {
        try
        {
            await _indexClient.DeleteIndexAsync(_indexName);
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            // Index doesn't exist, nothing to delete
        }
    }
}
