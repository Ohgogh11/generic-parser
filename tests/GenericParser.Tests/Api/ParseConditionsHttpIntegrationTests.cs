using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using GenericParser.Api.Controllers;
using GenericParser.Api.Modules.OpenApi;
using GenericParser.Api.Modules.ParserCatalog;
using GenericParser.Api.Modules.ParserCatalog.DependencyInjection;
using GenericParser.Api.Modules.Parsing;
using GenericParser.Api.Modules.Schemas;
using GenericParser.Contracts.Modules.Queries;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace GenericParser.Tests.Api;

public sealed class ParseConditionsHttpIntegrationTests
{
    [Fact]
    public async Task OpenApi_DescribesExplicitPolymorphicContracts()
    {
        await using var application = CreateApplication();
        await application.StartAsync();

        try
        {
            var server = application.Services.GetRequiredService<IServer>();
            var addresses = server.Features.Get<IServerAddressesFeature>();
            var address = Assert.Single(addresses!.Addresses);
            using var client = new HttpClient { BaseAddress = new Uri(address) };

            using var response = await client.GetAsync("/openapi/v1.json");
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync();
            using var document = await JsonDocument.ParseAsync(stream);
            var schemas = document.RootElement
                .GetProperty("components")
                .GetProperty("schemas");

            Assert.Equal(5, schemas.GetProperty("Query").GetProperty("anyOf").GetArrayLength());
            Assert.Equal(4, schemas.GetProperty("FieldQuery").GetProperty("anyOf").GetArrayLength());
            Assert.Equal(3, schemas.GetProperty("FieldDefinition").GetProperty("oneOf").GetArrayLength());
            Assert.Equal(
                "#/components/schemas/Query",
                GetArrayItemReference(schemas, "QuerySubQuery", "queries"));
            Assert.Equal(
                "#/components/schemas/FieldQuery",
                GetArrayItemReference(schemas, "QueryNestedField", "terms"));
            Assert.Equal(
                "#/components/schemas/FieldDefinition",
                GetDictionaryValueReference(schemas, "ParserSchema", "fields"));
            Assert.Equal(
                "ContentField",
                schemas.GetProperty("QueryContentField")
                    .GetProperty("properties")
                    .GetProperty("type")
                    .GetProperty("enum")[0]
                    .GetString());
        }
        finally
        {
            await application.StopAsync();
        }
    }

    [Fact]
    public async Task Parse_RejectsMissingNestedChildTypeDuringModelBinding()
    {
        const string json = """
            {
              "schema": {
                "id": "catalog",
                "version": "1.0"
              },
              "conditions": {
                "queryGroups": [
                  {
                    "query": {
                      "type": "NestedField",
                      "field": "comments",
                      "terms": [
                        {
                          "field": "rating",
                          "terms": [
                            {
                              "type": "NumberTerm",
                              "value": 3
                            }
                          ]
                        }
                      ]
                    }
                  }
                ]
              }
            }
            """;
        await using var application = CreateApplication();
        await application.StartAsync();

        try
        {
            var server = application.Services.GetRequiredService<IServer>();
            var addresses = server.Features.Get<IServerAddressesFeature>();
            var address = Assert.Single(addresses!.Addresses);
            using var client = new HttpClient { BaseAddress = new Uri(address) };
            using var content = new StringContent(
                json,
                Encoding.UTF8,
                "application/json");

            using var response = await client.PostAsync(
                "/api/v1/search/parse",
                content);
            var responseBody = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            using var document = JsonDocument.Parse(responseBody);
            var errors = document.RootElement.GetProperty("errors");
            const string expectedPath =
                "$.conditions.queryGroups[0].query.terms[0]";
            Assert.True(errors.TryGetProperty(expectedPath, out var messages));
            Assert.Equal(
                "Required field query property 'type' is missing.",
                messages[0].GetString());
        }
        finally
        {
            await application.StopAsync();
        }
    }

    private static WebApplication CreateApplication()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Production
        });

        builder.Logging.ClearProviders();
        builder.WebHost.UseKestrel(options =>
            options.Listen(IPAddress.Loopback, 0));
        builder.Services.AddProblemDetails();
        builder.Services.AddOpenApi(options =>
        {
            options.AddSchemaTransformer<StringEnumSchemaTransformer>();
            options.AddSchemaTransformer<PolymorphicContractSchemaTransformer>();
            options.AddDocumentTransformer<PolymorphicContractDocumentTransformer>();
        });
        builder.Services
            .AddControllers(options =>
                options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true)
            .AddApplicationPart(typeof(ParseConditionsController).Assembly)
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.AllowOutOfOrderMetadataProperties = true;
                options.JsonSerializerOptions.TypeInfoResolverChain.Insert(
                    0,
                    new RequiredQueryTypeDiscriminatorResolver());
                options.JsonSerializerOptions.Converters.Add(
                    new JsonStringEnumConverter(allowIntegerValues: false));
            });
        builder.Services.AddSingleton<ISchemaProvider, FileSchemaProvider>();
        builder.Services.AddElasticParsers();
        builder.Services.AddSolrParsers();
        builder.Services.AddSingleton<ParserTargetCatalog>();
        builder.Services.AddScoped<ParseConditionsOrchestrator>();

        var application = builder.Build();
        application.UseExceptionHandler();
        application.MapOpenApi();
        application.MapControllers();
        return application;
    }

    private static string? GetArrayItemReference(
        JsonElement schemas,
        string schemaName,
        string propertyName) =>
        schemas.GetProperty(schemaName)
            .GetProperty("properties")
            .GetProperty(propertyName)
            .GetProperty("items")
            .GetProperty("$ref")
            .GetString();

    private static string? GetDictionaryValueReference(
        JsonElement schemas,
        string schemaName,
        string propertyName) =>
        schemas.GetProperty(schemaName)
            .GetProperty("properties")
            .GetProperty(propertyName)
            .GetProperty("additionalProperties")
            .GetProperty("$ref")
            .GetString();
}
