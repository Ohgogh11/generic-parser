using System.Text.Json.Serialization;
using GenericParser.Api.Modules.OpenApi;
using GenericParser.Api.Modules.ParserCatalog;
using GenericParser.Api.Modules.Parsing;
using GenericParser.Api.Modules.Schemas;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi(options =>
    options.AddSchemaTransformer<StringEnumSchemaTransformer>());
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.AllowOutOfOrderMetadataProperties = true;
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter(allowIntegerValues: false));
        options.JsonSerializerOptions.WriteIndented = true;
    });

builder.Services.AddSingleton<ISchemaProvider, FileSchemaProvider>();
builder.Services.AddSingleton<ParserPluginCatalog>();
builder.Services.AddScoped<ParseConditionsOrchestrator>();

var app = builder.Build();

app.Services.GetRequiredService<ParserPluginCatalog>().Load();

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
app.MapGet("/api/v1/parsers", (ParserPluginCatalog catalog) =>
    Results.Ok(catalog.ParserIds));

app.Run();

public partial class Program;
