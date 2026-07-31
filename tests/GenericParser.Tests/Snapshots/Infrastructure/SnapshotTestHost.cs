using System.Text.Json;
using GenericParser.Api.Modules.ParserCatalog;
using GenericParser.Api.Modules.Parsing;
using GenericParser.Api.Modules.Parsing.Models;
using GenericParser.Api.Modules.Schemas;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace GenericParser.Tests.Snapshots.Infrastructure;

internal sealed class SnapshotTestHost : IDisposable
{
    private readonly ParserPluginCatalog _catalog;
    private readonly ParseConditionsOrchestrator _orchestrator;

    public SnapshotTestHost()
    {
        var repositoryRoot = SnapshotCaseDiscovery.FindRepositoryRoot();
        var apiRoot = Path.Combine(repositoryRoot, "src", "GenericParser.Api");
        var outputDirectory = new DirectoryInfo(
            AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
        var targetFramework = outputDirectory.Name;
        var configurationName = outputDirectory.Parent?.Name
            ?? throw new DirectoryNotFoundException("Could not determine the test build configuration.");
        var pluginPath = Path.Combine(
            apiRoot,
            "bin",
            configurationName,
            targetFramework,
            "plugins");

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ParserPlugins:RootPath"] = pluginPath
            })
            .Build();

        _catalog = new ParserPluginCatalog(
            configuration,
            NullLogger<ParserPluginCatalog>.Instance);
        _catalog.Load();

        var schemaProvider = new FileSchemaProvider(new SnapshotHostEnvironment(apiRoot));
        _orchestrator = new ParseConditionsOrchestrator(
            schemaProvider,
            _catalog,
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

    public void Dispose() => _catalog.Dispose();

    private sealed class SnapshotHostEnvironment(string contentRootPath) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;

        public string ApplicationName { get; set; } = "GenericParser.Tests";

        public string ContentRootPath { get; set; } = contentRootPath;

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
