using System.Text.Json;
using GenericParser.Api.Modules.ParserCatalog;
using GenericParser.Api.Modules.ParserCatalog.DependencyInjection;
using GenericParser.Api.Modules.Parsing;
using GenericParser.Api.Modules.Parsing.Models;
using GenericParser.Api.Modules.Schemas;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace GenericParser.Tests.Snapshots.Infrastructure;

internal sealed class SnapshotTestHost : IDisposable
{
    private readonly ServiceProvider _services;
    private readonly ParseConditionsOrchestrator _orchestrator;

    public SnapshotTestHost()
    {
        var repositoryRoot = SnapshotCaseDiscovery.FindRepositoryRoot();
        var apiRoot = Path.Combine(repositoryRoot, "src", "GenericParser.Api");
        var services = new ServiceCollection();
        services.AddElasticParsers();
        services.AddSolrParsers();
        services.AddSingleton<ParserTargetCatalog>();
        _services = services.BuildServiceProvider();

        var schemaProvider = new FileSchemaProvider(new SnapshotHostEnvironment(apiRoot));
        _orchestrator = new ParseConditionsOrchestrator(
            schemaProvider,
            _services.GetRequiredService<ParserTargetCatalog>(),
            NullLogger<ParseConditionsOrchestrator>.Instance);
    }

    public async Task<ParseConditionsResponse> ExecuteAsync(
        string conditionPath,
        CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(conditionPath);
        var request = await JsonSerializer.DeserializeAsync<ParseConditionsRequest>(
            stream,
            SnapshotJson.RequestOptions,
            cancellationToken) ?? throw new InvalidDataException(
                $"Snapshot input '{conditionPath}' is empty.");

        return await _orchestrator.ExecuteAsync(request, cancellationToken);
    }

    public void Dispose() => _services.Dispose();

    private sealed class SnapshotHostEnvironment(string contentRootPath) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;

        public string ApplicationName { get; set; } = "GenericParser.Tests";

        public string ContentRootPath { get; set; } = contentRootPath;

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
