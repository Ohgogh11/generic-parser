using System.Text.Json.Serialization;

namespace GenericParser.Contracts.Schemas;

[JsonConverter(typeof(FieldDefinitionJsonConverter))]
public abstract record FieldDefinition
{
    protected FieldDefinition(
        FieldDefinitionType type,
        IReadOnlyDictionary<string, ParserFieldMapping> parsers)
    {
        Type = type;
        Parsers = parsers;
    }

    [JsonPropertyName("type")]
    [JsonPropertyOrder(-1)]
    public FieldDefinitionType Type { get; }

    public IReadOnlyDictionary<string, ParserFieldMapping> Parsers { get; }
}
