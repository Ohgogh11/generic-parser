using System.Text.Json.Serialization;

namespace GenericParser.Contracts.Modules.Queries;

[JsonConverter(typeof(QueryRelationJsonConverter))]
public enum QueryRelation
{
    [JsonStringEnumMemberName("AND")]
    And = 1,

    [JsonStringEnumMemberName("OR")]
    Or = 2
}

public sealed class QueryRelationJsonConverter : JsonStringEnumConverter<QueryRelation>
{
    public QueryRelationJsonConverter()
        : base(namingPolicy: null, allowIntegerValues: false)
    {
    }
}
