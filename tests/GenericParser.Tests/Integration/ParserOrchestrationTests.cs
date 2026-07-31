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
                [new ContentField("author", [new TextTerm("alice")])]))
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
            response.Results["solr"].Issues,
            issue => issue.Code is "solr.nested_field_unsupported" or "field_mapping_missing");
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
                ["comments"] = new NestedFieldDefinition(
                    new Dictionary<string, FieldDefinition>
                    {
                        ["author"] = new ContentFieldDefinition(
                            ContentMatchMode.Exact,
                            new Dictionary<string, ParserFieldMapping>
                            {
                                ["elastic"] = new(["comments.author.keyword"])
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
