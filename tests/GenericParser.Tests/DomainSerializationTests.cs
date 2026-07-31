using System.Text.Json;
using System.Text.Json.Serialization;
using GenericParser.Contracts.Modules;
using GenericParser.Contracts.Modules.Queries;
using GenericParser.Contracts.Modules.Queries.FieldQueries;

namespace GenericParser.Tests;

public sealed class DomainSerializationTests
{
    [Fact]
    public void Conditions_UsesTypeAsTheQueryDiscriminator()
    {
        const string json = """
            {
              "queryGroups": [
                {
                  "query": {
                    "field": "description",
                    "type": "Content",
                    "terms": [
                      { "value": "red shoes" }
                    ]
                  }
                }
              ]
            }
            """;

        var options = CreateJsonOptions();

        var conditions = JsonSerializer.Deserialize<Conditions>(json, options);

        var content = Assert.IsType<ContentField>(conditions!.QueryGroups[0].Query);
        Assert.Equal("description", content.Field);
        Assert.Equal("red shoes", content.Terms[0].Value);
        Assert.DoesNotContain(
            typeof(FieldQuery).GetProperties(),
            property => property.Name == "MatchMode");
    }

    [Fact]
    public void Conditions_DeserializesNumericFieldsInsideNestedHierarchy()
    {
        const string json = """
            {
              "queryGroups": [
                {
                  "query": {
                    "type": "Nested",
                    "field": "products",
                    "terms": [
                      {
                        "type": "Number",
                        "field": "price",
                        "terms": [
                          { "value": 19.95 }
                        ]
                      },
                      {
                        "type": "Range",
                        "field": "rating",
                        "terms": [
                          {
                            "lower": 3,
                            "upper": 5,
                            "includeUpper": false
                          }
                        ]
                      }
                    ]
                  }
                }
              ]
            }
            """;

        var options = CreateJsonOptions();

        var conditions = JsonSerializer.Deserialize<Conditions>(json, options);

        var nested = Assert.IsType<NestedField>(conditions!.QueryGroups[0].Query);
        var number = Assert.IsType<NumberField>(nested.Terms[0]);
        var range = Assert.IsType<RangeField>(nested.Terms[1]);

        Assert.Equal(19.95m, number.Terms[0].Value);
        Assert.Equal(3m, range.Terms[0].Lower);
        Assert.Equal(5m, range.Terms[0].Upper);
        Assert.True(range.Terms[0].IncludeLower);
        Assert.False(range.Terms[0].IncludeUpper);
    }

    [Theory]
    [InlineData("AND", QueryRelation.And)]
    [InlineData("OR", QueryRelation.Or)]
    public void Conditions_ConvertsStringRelationToEnum(
        string wireValue,
        QueryRelation expected)
    {
        var json = $$"""
            {
              "queryGroups": [
                {
                  "query": {
                    "type": "SubQuery",
                    "relation": "{{wireValue}}",
                    "queries": [
                      {
                        "type": "Content",
                        "field": "title",
                        "terms": [{ "value": "sale" }]
                      }
                    ]
                  }
                }
              ]
            }
            """;
        var options = CreateJsonOptions();

        var conditions = JsonSerializer.Deserialize<Conditions>(json, options);

        var subQuery = Assert.IsType<SubQuery>(conditions!.QueryGroups[0].Query);
        Assert.Equal(expected, subQuery.Relation);
        Assert.Contains(
            $"\"relation\":\"{wireValue}\"",
            JsonSerializer.Serialize(conditions, options));
    }

    [Fact]
    public void Conditions_RejectsNumericRelation()
    {
        const string json = """
            {
              "queryGroups": [
                {
                  "query": {
                    "type": "SubQuery",
                    "relation": 1,
                    "queries": []
                  }
                }
              ]
            }
            """;

        Assert.Throws<JsonException>(() =>
            JsonSerializer.Deserialize<Conditions>(json, CreateJsonOptions()));
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            AllowOutOfOrderMetadataProperties = true
        };
        options.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
        return options;
    }
}
