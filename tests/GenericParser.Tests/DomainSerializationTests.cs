using System.Text.Json;
using System.Text.Json.Serialization;
using GenericParser.Contracts.Modules;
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

        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            AllowOutOfOrderMetadataProperties = true
        };
        options.Converters.Add(new JsonStringEnumConverter());

        var conditions = JsonSerializer.Deserialize<Conditions>(json, options);

        var content = Assert.IsType<ContentField>(conditions!.QueryGroups[0].Query);
        Assert.Equal("description", content.Field);
        Assert.Equal("red shoes", content.Terms[0].Value);
        Assert.DoesNotContain(
            typeof(FieldQuery).GetProperties(),
            property => property.Name == "MatchMode");
    }
}
