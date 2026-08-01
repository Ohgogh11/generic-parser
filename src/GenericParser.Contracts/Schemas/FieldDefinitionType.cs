using System.Text.Json.Serialization;

namespace GenericParser.Contracts.Schemas;

[JsonConverter(typeof(FieldDefinitionTypeJsonConverter))]
public enum FieldDefinitionType
{
    ContentField,
    NestedField,
    NumberField
}

public sealed class FieldDefinitionTypeJsonConverter : JsonStringEnumConverter<FieldDefinitionType>
{
    public FieldDefinitionTypeJsonConverter()
        : base(namingPolicy: null, allowIntegerValues: false)
    {
    }
}
