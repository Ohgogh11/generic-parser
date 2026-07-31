using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using GenericParser.Api.Modules.ParserCatalog;
using GenericParser.Api.Modules.Parsing;
using GenericParser.Api.Modules.Parsing.Models;
using GenericParser.Api.Modules.Schemas;
using GenericParser.Contracts.Modules;
using GenericParser.Contracts.Modules.Queries;
using GenericParser.Contracts.Modules.Queries.FieldQueries;
using GenericParser.Contracts.Modules.Terms;
using GenericParser.Contracts.Schemas;

namespace GenericParser.Tests.Integration;

public sealed class ParserOrchestrationTests
{
    [Fact]
    public async Task ExecuteAsync_ParsesAllValidTargetsAndAppliesElasticOverride()
    {
        var schema = CreateSchema();
        using var catalog = CreateCatalog();
        var orchestrator = new ParseConditionsOrchestrator(
            new StubSchemaProvider(schema),
            catalog,
            NullLogger<ParseConditionsOrchestrator>.Instance);
        var conditions = new Conditions(
        [
            new QueryGroup(new SubQuery(QueryRelation.And,
            [
                new ContentField("description",
                [
                    new TextTerm("red shoes"),
                    new TextTerm("waterproof")
                ]),
                new ContentField("title", [new TextTerm("sale")])
            ]))
        ]);

        var response = await orchestrator.ExecuteAsync(
            new ParseConditionsRequest(
                new SchemaReference("catalog", "1.0"),
                conditions),
            CancellationToken.None);

        Assert.Equal(ParseRequestStatus.Succeeded, response.Status);
        Assert.Equal(ParserExecutionStatus.Succeeded, response.Results["elastic"].Status);
        Assert.Equal(ParserExecutionStatus.Succeeded, response.Results["solr"].Status);
        Assert.Contains(
            "description_search",
            response.Results["elastic"].Artifact!.Value.ToJsonString());
        Assert.Contains(
            "des:",
            response.Results["solr"].Artifact!.Value.ToJsonString());
    }

    [Fact]
    public async Task ExecuteAsync_DoesNotParseTargetWhoseRecursiveValidationFails()
    {
        var schema = CreateSchema();
        using var catalog = CreateCatalog();
        var orchestrator = new ParseConditionsOrchestrator(
            new StubSchemaProvider(schema),
            catalog,
            NullLogger<ParseConditionsOrchestrator>.Instance);
        var conditions = new Conditions(
        [
            new QueryGroup(new NestedField(
                "comments",
                [
                    new ContentField("author", [new TextTerm("alice")]),
                    new NumberField("rating", [new NumberTerm(5)])
                ]))
        ]);

        var response = await orchestrator.ExecuteAsync(
            new ParseConditionsRequest(
                new SchemaReference("catalog", "1.0"),
                conditions),
            CancellationToken.None);

        Assert.Equal(ParseRequestStatus.Partial, response.Status);
        Assert.Equal(ParserExecutionStatus.Succeeded, response.Results["elastic"].Status);
        Assert.Equal(ParserExecutionStatus.Invalid, response.Results["solr"].Status);
        Assert.Contains(
            "comments.rating",
            response.Results["elastic"].Artifact!.Value.ToJsonString());
        Assert.Contains(
            "\"must\"",
            response.Results["elastic"].Artifact!.Value.ToJsonString());
        Assert.Contains(
            response.Results["solr"].Issues,
            issue => issue.Code is "solr.nested_field_unsupported" or "field_mapping_missing");
    }

    [Fact]
    public async Task ExecuteAsync_ParsesExactNumbersAndNumericRanges()
    {
        var schema = CreateSchema();
        using var catalog = CreateCatalog();
        var orchestrator = new ParseConditionsOrchestrator(
            new StubSchemaProvider(schema),
            catalog,
            NullLogger<ParseConditionsOrchestrator>.Instance);
        var conditions = new Conditions(
        [
            new QueryGroup(new SubQuery(QueryRelation.And,
            [
                new NumberField("price", [new NumberTerm(19.95m), new NumberTerm(29.95m)]),
                new RangeField("price",
                [
                    new RangeTerm(10m, 50m, IncludeLower: true, IncludeUpper: false)
                ])
            ]))
        ]);

        var response = await orchestrator.ExecuteAsync(
            new ParseConditionsRequest(
                new SchemaReference("catalog", "1.0"),
                conditions),
            CancellationToken.None);

        Assert.Equal(ParseRequestStatus.Succeeded, response.Status);
        var elastic = response.Results["elastic"].Artifact!.Value.ToJsonString();
        var solr = response.Results["solr"].Artifact!.Value.ToJsonString();

        Assert.Contains("\"terms\"", elastic);
        Assert.Contains("19.95", elastic);
        Assert.Contains("\"gte\":10", elastic);
        Assert.Contains("\"lt\":50", elastic);
        Assert.Contains("price_d:(19.95 OR 29.95)", solr);
        Assert.Contains("price_d:[10 TO 50}", solr);
    }

    [Fact]
    public async Task ExecuteAsync_RejectsAnInvertedNumericRangeForEveryTarget()
    {
        var schema = CreateSchema();
        using var catalog = CreateCatalog();
        var orchestrator = new ParseConditionsOrchestrator(
            new StubSchemaProvider(schema),
            catalog,
            NullLogger<ParseConditionsOrchestrator>.Instance);
        var conditions = new Conditions(
        [
            new QueryGroup(new RangeField(
                "price",
                [new RangeTerm(50m, 10m)]))
        ]);

        var response = await orchestrator.ExecuteAsync(
            new ParseConditionsRequest(
                new SchemaReference("catalog", "1.0"),
                conditions),
            CancellationToken.None);

        Assert.Equal(ParseRequestStatus.Invalid, response.Status);
        Assert.All(response.Results.Values, result =>
        {
            Assert.Equal(ParserExecutionStatus.Invalid, result.Status);
            Assert.Contains(result.Issues, issue => issue.Code.Contains("range", StringComparison.Ordinal));
        });
    }

    private static ParserPluginCatalog CreateCatalog()
    {
        var root = FindRepositoryRoot();
        var pluginPath = Path.Combine(
            root,
            "src",
            "GenericParser.Api",
            "bin",
            "Debug",
            "net10.0",
            "plugins");
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ParserPlugins:RootPath"] = pluginPath
            })
            .Build();
        var catalog = new ParserPluginCatalog(
            configuration,
            NullLogger<ParserPluginCatalog>.Instance);
        catalog.Load();
        return catalog;
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "GenericParser.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("Could not locate the repository root.");
    }

    private static ParserSchema CreateSchema()
    {
        var elasticAnalyzerOptions = JsonDocument.Parse(
            """{ "analyzer": "description_search" }""").RootElement.Clone();

        return new ParserSchema(
            "catalog",
            "1.0",
            new Dictionary<string, FieldDefinition>
            {
                ["description"] = new ContentFieldDefinition(
                    ContentMatchMode.All,
                    new Dictionary<string, ParserFieldMapping>
                    {
                        ["elastic"] = new(
                            ["desc"],
                            [new ParserOverrideDefinition(
                                "content.analyzer",
                                elasticAnalyzerOptions)]),
                        ["solr"] = new(["des"])
                    }),
                ["title"] = new ContentFieldDefinition(
                    ContentMatchMode.Any,
                    new Dictionary<string, ParserFieldMapping>
                    {
                        ["elastic"] = new(["title", "title.keyword"]),
                        ["solr"] = new(["title_txt", "title_exact"])
                    }),
                ["price"] = new NumberFieldDefinition(
                    new Dictionary<string, ParserFieldMapping>
                    {
                        ["elastic"] = new(["price", "discounted_price"]),
                        ["solr"] = new(["price_d", "discounted_price_d"])
                    }),
                ["comments"] = new NestedFieldDefinition(
                    new Dictionary<string, FieldDefinition>
                    {
                        ["author"] = new ContentFieldDefinition(
                            ContentMatchMode.Exact,
                            new Dictionary<string, ParserFieldMapping>
                            {
                                ["elastic"] = new(["comments.author.keyword"])
                            }),
                        ["rating"] = new NumberFieldDefinition(
                            new Dictionary<string, ParserFieldMapping>
                            {
                                ["elastic"] = new(["comments.rating"])
                            })
                    },
                    new Dictionary<string, ParserFieldMapping>
                    {
                        ["elastic"] = new(["comments"])
                    })
            });
    }

    private sealed class StubSchemaProvider(ParserSchema schema) : ISchemaProvider
    {
        public ValueTask<ParserSchema?> GetAsync(
            string id,
            string version,
            CancellationToken cancellationToken) =>
            ValueTask.FromResult<ParserSchema?>(
                schema.Id == id && schema.Version == version ? schema : null);
    }
}
