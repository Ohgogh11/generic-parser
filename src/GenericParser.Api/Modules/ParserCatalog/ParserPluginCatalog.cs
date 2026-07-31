using GenericParser.Api.Infrastructure.Plugins;

namespace GenericParser.Api.Modules.ParserCatalog;

public sealed class ParserPluginCatalog(
    IConfiguration configuration,
    ILogger<ParserPluginCatalog> logger) : IDisposable
{
    private readonly object _gate = new();
    private IReadOnlyList<ParserPluginRuntime> _runtimes = Array.Empty<ParserPluginRuntime>();

    public IReadOnlyList<string> ParserIds =>
        _runtimes.Select(runtime => runtime.Descriptor.Id).ToArray();

    public void Load()
    {
        lock (_gate)
        {
            if (_runtimes.Count > 0)
            {
                return;
            }

            var configuredPath = configuration["ParserPlugins:RootPath"] ?? "plugins";
            var rootPath = Path.IsPathRooted(configuredPath)
                ? configuredPath
                : Path.Combine(AppContext.BaseDirectory, configuredPath);

            _runtimes = PluginDiscovery.LoadFrom(Path.GetFullPath(rootPath));
            logger.LogInformation(
                "Loaded parser plugins: {ParserIds}",
                string.Join(", ", ParserIds));
        }
    }

    internal IReadOnlyList<ParserPluginRuntime> Select(IReadOnlyList<string>? requestedIds)
    {
        if (_runtimes.Count == 0)
        {
            throw new InvalidOperationException("Parser plugins have not been loaded.");
        }

        if (requestedIds is null || requestedIds.Count == 0)
        {
            return _runtimes;
        }

        var requested = requestedIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var unknown = requested.Except(ParserIds, StringComparer.OrdinalIgnoreCase).ToArray();
        if (unknown.Length > 0)
        {
            throw new UnknownParserException(unknown);
        }

        return _runtimes.Where(runtime => requested.Contains(runtime.Descriptor.Id)).ToArray();
    }

    public void Dispose()
    {
        foreach (var runtime in _runtimes)
        {
            runtime.Dispose();
        }

        _runtimes = Array.Empty<ParserPluginRuntime>();
    }
}
