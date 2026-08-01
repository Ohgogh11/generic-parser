using System.Text.Json.Serialization;
using GenericParser.Api.Modules.OpenApi;
using GenericParser.Api.Modules.ParserCatalog;
using GenericParser.Api.Modules.ParserCatalog.DependencyInjection;
using GenericParser.Api.Modules.Parsing;
using GenericParser.Api.Modules.Schemas;
using GenericParser.Contracts.Modules.Queries;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi(options =>
{
    options.AddSchemaTransformer<StringEnumSchemaTransformer>();
    options.AddSchemaTransformer<PolymorphicContractSchemaTransformer>();
    options.AddDocumentTransformer<PolymorphicContractDocumentTransformer>();
});
builder.Services.AddControllers(options =>
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true)
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.AllowOutOfOrderMetadataProperties = true;
        options.JsonSerializerOptions.TypeInfoResolverChain.Insert(
            0,
            new RequiredQueryTypeDiscriminatorResolver());
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter(allowIntegerValues: false));
        options.JsonSerializerOptions.WriteIndented = true;
    });

builder.Services.AddSingleton<ISchemaProvider, FileSchemaProvider>();
builder.Services.AddElasticParsers();
builder.Services.AddSolrParsers();
builder.Services.AddSingleton<ParserTargetCatalog>();
builder.Services.AddScoped<ParseConditionsOrchestrator>();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.WithTitle("Generic Parser API"));
    app.MapGet("/", () => Results.Redirect("/scalar/v1"))
        .ExcludeFromDescription();
}

app.MapControllers();
app.MapGet("/health/live", () => Results.Ok(new { status = "healthy" }));
app.MapGet("/api/v1/parsers", (ParserTargetCatalog catalog) =>
    Results.Ok(catalog.ParserIds));

app.Run();

public partial class Program;
