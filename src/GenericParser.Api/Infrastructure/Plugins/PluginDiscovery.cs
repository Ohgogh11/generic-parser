using System.Reflection;
using GenericParser.Contracts.Modules;
using GenericParser.Contracts.Parsing;
using GenericParser.Contracts.Plugins;

namespace GenericParser.Api.Infrastructure.Plugins;

internal static class PluginDiscovery
{
    private const int ContractMajor = 1;

    public static IReadOnlyList<ParserPluginRuntime> LoadFrom(string rootPath)
    {
        if (!Directory.Exists(rootPath))
        {
            throw new DirectoryNotFoundException(
                $"Parser plugin directory '{rootPath}' does not exist.");
        }

        var runtimes = new List<ParserPluginRuntime>();

        foreach (var pluginPath in Directory.EnumerateFiles(
                     rootPath,
                     "GenericParser.Parsers.*.dll",
                     SearchOption.AllDirectories)
                 .OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
        {
            PluginLoadContext? loadContext = null;

            try
            {
                loadContext = new PluginLoadContext(pluginPath);
                var assembly = loadContext.LoadFromAssemblyPath(Path.GetFullPath(pluginPath));
                var moduleTypes = ParserReflectionScanner.GetLoadableTypes(assembly)
                    .Where(type => type is { IsAbstract: false, IsInterface: false } &&
                        typeof(IParserModule).IsAssignableFrom(type))
                    .ToArray();

                if (moduleTypes.Length != 1)
                {
                    throw new InvalidOperationException(
                        $"Plugin '{pluginPath}' must contain exactly one IParserModule; " +
                        $"found {moduleTypes.Length}.");
                }

                var module = (IParserModule)(Activator.CreateInstance(moduleTypes[0]) ??
                    throw new InvalidOperationException(
                        $"Could not instantiate module '{moduleTypes[0].FullName}'."));

                if (module.Descriptor.ContractMajor != ContractMajor)
                {
                    throw new InvalidOperationException(
                        $"Plugin '{module.Descriptor.Id}' uses contract major " +
                        $"{module.Descriptor.ContractMajor}; host requires {ContractMajor}.");
                }

                var dispatcher = ParserReflectionScanner.Scan(assembly);
                if (!dispatcher.Contains<Conditions, TargetArtifact>())
                {
                    throw new InvalidOperationException(
                        $"Plugin '{module.Descriptor.Id}' has no ConditionsParser producing TargetArtifact.");
                }

                runtimes.Add(new ParserPluginRuntime(
                    module.Descriptor,
                    dispatcher,
                    loadContext));
                loadContext = null;
            }
            finally
            {
                loadContext?.Unload();
            }
        }

        var duplicateId = runtimes.GroupBy(
                runtime => runtime.Descriptor.Id,
                StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(group => group.Count() > 1);

        if (duplicateId is not null)
        {
            foreach (var runtime in runtimes)
            {
                runtime.Dispose();
            }

            throw new InvalidOperationException(
                $"Multiple parser plugins use target id '{duplicateId.Key}'.");
        }

        if (runtimes.Count == 0)
        {
            throw new InvalidOperationException(
                $"No parser plugins were discovered under '{rootPath}'.");
        }

        return runtimes;
    }
}
