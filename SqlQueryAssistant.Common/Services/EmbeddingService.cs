using Azure;
using Azure.AI.OpenAI;
using OpenAI.Embeddings;

namespace SqlQueryAssistant.Common.Services;

public class EmbeddingService
{
    private readonly EmbeddingClient _embeddingClient;
    private readonly string _deploymentName;

    public EmbeddingService(string endpoint, string apiKey, string embeddingDeploymentName)
    {
        _deploymentName = embeddingDeploymentName;
        var azureClient = new AzureOpenAIClient(new Uri(endpoint), new AzureKeyCredential(apiKey));
        _embeddingClient = azureClient.GetEmbeddingClient(_deploymentName);
    }

    public async Task<ReadOnlyMemory<float>> GetEmbeddingAsync(string input)
    {
        var response = await _embeddingClient.GenerateEmbeddingAsync(input);
        return response.Value.ToFloats();
    }

    public async Task<List<ReadOnlyMemory<float>>> GetEmbeddingsAsync(IEnumerable<string> inputs)
    {
        var inputList = inputs.ToList();
        var embeddings = new List<ReadOnlyMemory<float>>();

        foreach (var input in inputList)
        {
            var embedding = await GetEmbeddingAsync(input);
            embeddings.Add(embedding);
        }

        return embeddings;
    }
}
