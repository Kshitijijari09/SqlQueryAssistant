using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SqlQueryAssistant.Common.Services;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

// Configure services
builder.Services.AddSingleton(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();

    // Azure OpenAI settings
    var openAiEndpoint = configuration["AzureOpenAI:Endpoint"] ?? throw new InvalidOperationException("AzureOpenAI:Endpoint is required");
    var openAiApiKey = configuration["AzureOpenAI:ApiKey"] ?? throw new InvalidOperationException("AzureOpenAI:ApiKey is required");
    var embeddingDeployment = configuration["AzureOpenAI:EmbeddingDeployment"] ?? throw new InvalidOperationException("AzureOpenAI:EmbeddingDeployment is required");

    return new EmbeddingService(openAiEndpoint, openAiApiKey, embeddingDeployment);
});

builder.Services.AddSingleton(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();

    var searchEndpoint = configuration["AzureSearch:Endpoint"] ?? throw new InvalidOperationException("AzureSearch:Endpoint is required");
    var searchApiKey = configuration["AzureSearch:ApiKey"] ?? throw new InvalidOperationException("AzureSearch:ApiKey is required");
    var searchIndexName = configuration["AzureSearch:IndexName"] ?? "schema-vectors";

    return new SearchIndexService(searchEndpoint, searchApiKey, searchIndexName);
});

builder.Services.AddSingleton(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    var embeddingService = sp.GetRequiredService<EmbeddingService>();

    var searchEndpoint = configuration["AzureSearch:Endpoint"] ?? throw new InvalidOperationException("AzureSearch:Endpoint is required");
    var searchApiKey = configuration["AzureSearch:ApiKey"] ?? throw new InvalidOperationException("AzureSearch:ApiKey is required");
    var searchIndexName = configuration["AzureSearch:IndexName"] ?? "schema-vectors";

    return new VectorStorageService(searchEndpoint, searchApiKey, searchIndexName, embeddingService);
});

builder.Services.AddSingleton(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    var vectorStorageService = sp.GetRequiredService<VectorStorageService>();

    var openAiEndpoint = configuration["AzureOpenAI:Endpoint"] ?? throw new InvalidOperationException("AzureOpenAI:Endpoint is required");
    var openAiApiKey = configuration["AzureOpenAI:ApiKey"] ?? throw new InvalidOperationException("AzureOpenAI:ApiKey is required");
    var completionDeployment = configuration["AzureOpenAI:CompletionDeployment"] ?? throw new InvalidOperationException("AzureOpenAI:CompletionDeployment is required");

    return new SchemaRetrievalService(vectorStorageService, openAiEndpoint, openAiApiKey, completionDeployment);
});

builder.Services.AddSingleton(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();

    var sqlConnectionString = configuration["SqlServer:ConnectionString"] ?? throw new InvalidOperationException("SqlServer:ConnectionString is required");
    var databaseName = configuration["SqlServer:DatabaseName"] ?? "PaymentDB";

    return new SchemaService(sqlConnectionString, databaseName);
});

builder.Services.AddSingleton(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();

    var sqlConnectionString = configuration["SqlServer:ConnectionString"] ?? throw new InvalidOperationException("SqlServer:ConnectionString is required");

    return new SqlExecutorService(sqlConnectionString);
});

builder.Services
    .AddApplicationInsightsTelemetryWorkerService()
    .ConfigureFunctionsApplicationInsights();

builder.Build().Run();
