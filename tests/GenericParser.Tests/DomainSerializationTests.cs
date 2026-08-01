using System.Text.Json;
using System.Text.Json.Serialization;
using GenericParser.Contracts.Modules;
using GenericParser.Contracts.Modules.Queries;
using GenericParser.Contracts.Modules.Queries.FieldQueries;
using GenericParser.Contracts.Modules.Terms;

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
                    "type": "ContentField",
                    "terms": [
                      { "type": "TextTerm", "value": "red shoes" }
                    ]
                  }
                }
              ]
            }
            """;

        var options = CreateJsonOptions();

        var conditions = JsonSerializer.Deserialize<Conditions>(json, options);

        var content = Assert.IsType<ContentField>(conditions!.QueryGroups[0].Query);
        Assert.Equal(QueryType.ContentField, content.Type);
        Assert.Equal("description", content.Field);
        Assert.Equal(TermType.TextTerm, content.Terms[0].Type);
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
                    "type": "NestedField",
                    "field": "products",
                    "terms": [
                      {
                        "type": "NumberField",
                        "field": "price",
                        "terms": [
                          { "type": "NumberTerm", "value": 19.95 }
                        ]
                      },
                      {
                        "type": "RangeField",
                        "field": "rating",
                        "terms": [
                          {
                            "type": "RangeTerm",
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

        Assert.Equal(QueryType.NestedField, nested.Type);
        Assert.Equal(QueryType.NumberField, number.Type);
        Assert.Equal(QueryType.RangeField, range.Type);
        Assert.Equal(TermType.NumberTerm, number.Terms[0].Type);
        Assert.Equal(TermType.RangeTerm, range.Terms[0].Type);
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
                        "type": "ContentField",
                        "field": "title",
                        "terms": [{ "type": "TextTerm", "value": "sale" }]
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
        Assert.Equal(QueryType.SubQuery, subQuery.Type);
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

    [Fact]
    public void Conditions_RejectsNestedChildWithoutType()
    {
        const string json = """
            {
              "queryGroups": [
                {
                  "query": {
                    "type": "NestedField",
                    "field": "comments",
                    "terms": [
                      {
                        "field": "rating",
                        "terms": [
                          { "type": "NumberTerm", "value": 3 }
                        ]
                      }
                    ]
                  }
                }
              ]
            }
            """;

        var exception = Assert.Throws<JsonException>(() =>
            JsonSerializer.Deserialize<Conditions>(json, CreateJsonOptions()));

        Assert.Contains("type", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("\"UnknownField\"")]
    [InlineData("1")]
    public void Conditions_RejectsUnknownOrNonStringQueryType(string typeJson)
    {
        var json = $$"""
            {
              "queryGroups": [
                {
                  "query": {
                    "type": {{typeJson}}
                  }
                }
              ]
            }
            """;

        var exception = Assert.Throws<JsonException>(() =>
            JsonSerializer.Deserialize<Conditions>(json, CreateJsonOptions()));

        Assert.Contains("type", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Conditions_RejectsSubQueryInsideNestedFieldTerms()
    {
        const string json = """
            {
              "queryGroups": [
                {
                  "query": {
                    "type": "NestedField",
                    "field": "comments",
                    "terms": [
                      {
                        "type": "SubQuery",
                        "relation": "AND",
                        "queries": []
                      }
                    ]
                  }
                }
              ]
            }
            """;

        var exception = Assert.Throws<JsonException>(() =>
            JsonSerializer.Deserialize<Conditions>(json, CreateJsonOptions()));

        Assert.Contains("SubQuery", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{ \"value\": 3 }")]
    [InlineData("{ \"type\": \"TextTerm\", \"value\": 3 }")]
    public void Conditions_RejectsMissingOrMismatchedTypedTermType(string termJson)
    {
        var json = $$"""
            {
              "queryGroups": [
                {
                  "query": {
                    "type": "NumberField",
                    "field": "rating",
                    "terms": [{{termJson}}]
                  }
                }
              ]
            }
            """;

        var exception = Assert.Throws<JsonException>(() =>
            JsonSerializer.Deserialize<Conditions>(json, CreateJsonOptions()));

        Assert.Contains("type", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Conditions_SerializationWritesEveryQueryAndTermType()
    {
        var conditions = new Conditions(
        [
            new QueryGroup(new SubQuery(
                QueryRelation.And,
                [
                    new ContentField(
                        "description",
                        [new TextTerm("sale")]),
                    new NumberField(
                        "price",
                        [new NumberTerm(10m)]),
                    new RangeField(
                        "price",
                        [new RangeTerm(Lower: 1m, Upper: 20m)]),
                    new NestedField(
                        "comments",
                        [
                            new ContentField(
                                "author",
                                [new TextTerm("alice")])
                        ])
                ]))
        ]);

        using var document = JsonDocument.Parse(
            JsonSerializer.Serialize(conditions, CreateJsonOptions()));
        var query = document.RootElement
            .GetProperty("queryGroups")[0]
            .GetProperty("query");
        var queries = query.GetProperty("queries");

        Assert.Equal("SubQuery", query.GetProperty("type").GetString());
        Assert.Equal("ContentField", queries[0].GetProperty("type").GetString());
        Assert.Equal(
            "TextTerm",
            queries[0].GetProperty("terms")[0].GetProperty("type").GetString());
        Assert.Equal("NumberField", queries[1].GetProperty("type").GetString());
        Assert.Equal(
            "NumberTerm",
            queries[1].GetProperty("terms")[0].GetProperty("type").GetString());
        Assert.Equal("RangeField", queries[2].GetProperty("type").GetString());
        Assert.Equal(
            "RangeTerm",
            queries[2].GetProperty("terms")[0].GetProperty("type").GetString());
        Assert.Equal("NestedField", queries[3].GetProperty("type").GetString());
        Assert.Equal(
            "ContentField",
            queries[3].GetProperty("terms")[0].GetProperty("type").GetString());
        Assert.Equal(
            "TextTerm",
            queries[3]
                .GetProperty("terms")[0]
                .GetProperty("terms")[0]
                .GetProperty("type")
                .GetString());
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            AllowOutOfOrderMetadataProperties = true
        };
        options.TypeInfoResolverChain.Insert(
            0,
            new RequiredQueryTypeDiscriminatorResolver());
        options.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
        return options;
    }
}
