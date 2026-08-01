using System.Text.Json;
using System.Text.Json.Serialization;

namespace GenericParser.Contracts.Schemas;

public sealed class FieldDefinitionJsonConverter : JsonConverter<FieldDefinition>
{
    public override FieldDefinition Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            throw new JsonException("A field definition cannot be null.");
        }

        using var document = JsonDocument.ParseValue(ref reader);
        var root = document.RootElement;

        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("A field definition must be a JSON object.");
        }

        if (!TryGetTypeProperty(root, options.PropertyNameCaseInsensitive, out var typeElement))
        {
            throw new JsonException("A field definition requires a string 'type' property.");
        }

        if (typeElement.ValueKind != JsonValueKind.String)
        {
            throw new JsonException("The field definition 'type' property must be a string.");
        }

        FieldDefinitionType definitionType;

        try
        {
            definitionType = typeElement.Deserialize<FieldDefinitionType>(options);
        }
        catch (JsonException exception)
        {
            throw new JsonException(
                $"Unknown field definition type '{typeElement.GetString()}'.",
                exception);
        }

        FieldDefinition? definition = definitionType switch
        {
            FieldDefinitionType.ContentField => root.Deserialize<ContentFieldDefinition>(options),
            FieldDefinitionType.NestedField => root.Deserialize<NestedFieldDefinition>(options),
            FieldDefinitionType.NumberField => root.Deserialize<NumberFieldDefinition>(options),
            _ => throw new JsonException($"Unknown field definition type '{typeElement.GetString()}'.")
        };

        if (definition is null)
        {
            throw new JsonException($"Field definition type '{definitionType}' could not be deserialized.");
        }

        if (definition.Type != definitionType)
        {
            throw new JsonException(
                $"Field definition type '{definitionType}' does not match the deserialized '{definition.Type}' definition.");
        }

        return definition;
    }

    public override void Write(
        Utf8JsonWriter writer,
        FieldDefinition value,
        JsonSerializerOptions options)
    {
        switch (value)
        {
            case ContentFieldDefinition content when value.Type == FieldDefinitionType.ContentField:
                JsonSerializer.Serialize(writer, content, options);
                break;
            case NestedFieldDefinition nested when value.Type == FieldDefinitionType.NestedField:
                JsonSerializer.Serialize(writer, nested, options);
                break;
            case NumberFieldDefinition number when value.Type == FieldDefinitionType.NumberField:
                JsonSerializer.Serialize(writer, number, options);
                break;
            default:
                throw new JsonException(
                    $"Field definition CLR type '{value.GetType().Name}' does not match its '{value.Type}' type value.");
        }
    }

    private static bool TryGetTypeProperty(
        JsonElement root,
        bool propertyNameCaseInsensitive,
        out JsonElement typeElement)
    {
        if (root.TryGetProperty("type", out typeElement))
        {
            return true;
        }

        if (propertyNameCaseInsensitive)
        {
            foreach (var property in root.EnumerateObject())
            {
                if (string.Equals(property.Name, "type", StringComparison.OrdinalIgnoreCase))
                {
                    typeElement = property.Value;
                    return true;
                }
            }
        }

        typeElement = default;
        return false;
    }
}
