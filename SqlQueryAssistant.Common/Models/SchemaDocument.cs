using Azure.Search.Documents.Indexes;
using Azure.Search.Documents.Indexes.Models;

namespace SqlQueryAssistant.Common.Models;

public class SchemaDocument
{
    [SimpleField(IsKey = true, IsFilterable = true)]
    public string Id { get; set; } = string.Empty;

    [SearchableField(IsFilterable = true)]
    public string SchemaName { get; set; } = string.Empty;

    [SearchableField(IsFilterable = true)]
    public string TableName { get; set; } = string.Empty;

    [SearchableField]
    public string Description { get; set; } = string.Empty;

    [VectorSearchField(VectorSearchDimensions = 3072, VectorSearchProfileName = "schema-vector-profile")]
    public ReadOnlyMemory<float>? Embedding { get; set; }
}
