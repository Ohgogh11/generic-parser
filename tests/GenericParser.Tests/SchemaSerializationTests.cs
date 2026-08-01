using System.Text.Json;
using GenericParser.Contracts.Schemas;

namespace GenericParser.Tests;

public sealed class SchemaSerializationTests
{
    [Fact]
    public void FieldDefinition_DeserializesExplicitTypeEnumsRecursively()
    {
        const string json = """
            {
              "type": "NestedField",
              "fields": {
                "rating": {
                  "type": "NumberField",
                  "parsers": {}
                }
              },
              "parsers": {}
            }
            """;

        var definition = JsonSerializer.Deserialize<FieldDefinition>(
            json,
            CreateJsonOptions());

        var nested = Assert.IsType<NestedFieldDefinition>(definition);
        Assert.Equal(FieldDefinitionType.NestedField, nested.Type);
        var number = Assert.IsType<NumberFieldDefinition>(nested.Fields["rating"]);
        Assert.Equal(FieldDefinitionType.NumberField, number.Type);
    }

    [Theory]
    [InlineData("{ \"parsers\": {} }", "requires")]
    [InlineData(
        "{ \"type\": \"UnknownField\", \"parsers\": {} }",
        "unknown")]
    [InlineData("{ \"type\": 1, \"parsers\": {} }", "must be a string")]
    public void FieldDefinition_RejectsInvalidType(
        string json,
        string expectedMessage)
    {
        var exception = Assert.Throws<JsonException>(() =>
            JsonSerializer.Deserialize<FieldDefinition>(json, CreateJsonOptions()));

        Assert.Contains(
            expectedMessage,
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    private static JsonSerializerOptions CreateJsonOptions() =>
        new(JsonSerializerDefaults.Web)
        {
            PropertyNameCaseInsensitive = true
        };
}
