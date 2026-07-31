using System.Reflection;
using GenericParser.Contracts.Parsing;

namespace GenericParser.Api.Infrastructure.Plugins;

internal static class ParserReflectionScanner
{
    public static ParserDispatcher Scan(Assembly assembly)
    {
        var parsers = new Dictionary<(Type Source, Type Result), IParserInvoker>();
        var overrides = new Dictionary<(Type Source, Type Result, string Key), IOverrideInvoker>();

        foreach (var implementationType in GetLoadableTypes(assembly)
                     .Where(type => type is { IsAbstract: false, IsInterface: false }))
        {
            var parserInterfaces = implementationType.GetInterfaces()
                .Where(contract => contract.IsGenericType &&
                    contract.GetGenericTypeDefinition() == typeof(IClassParser<,>))
                .ToArray();

            var overrideInterfaces = implementationType.GetInterfaces()
                .Where(contract => contract.IsGenericType &&
                    contract.GetGenericTypeDefinition() == typeof(IClassParserOverride<,>))
                .ToArray();

            if (parserInterfaces.Length == 0 && overrideInterfaces.Length == 0)
            {
                continue;
            }

            var implementation = Activator.CreateInstance(implementationType) ??
                throw new InvalidOperationException(
                    $"Could not instantiate parser '{implementationType.FullName}'. " +
                    "Parser classes must have a public parameterless constructor.");

            foreach (var parserInterface in parserInterfaces)
            {
                var genericArguments = parserInterface.GetGenericArguments();
                var invokerType = typeof(ParserInvoker<,>).MakeGenericType(genericArguments);
                var invoker = (IParserInvoker)Activator.CreateInstance(invokerType, implementation)!;
                var key = (invoker.SourceType, invoker.ResultType);

                if (!parsers.TryAdd(key, invoker))
                {
                    throw new InvalidOperationException(
                        $"Duplicate parser for '{key.SourceType.Name}' to '{key.ResultType.Name}' " +
                        $"in '{assembly.GetName().Name}'.");
                }
            }

            foreach (var overrideInterface in overrideInterfaces)
            {
                var genericArguments = overrideInterface.GetGenericArguments();
                var invokerType = typeof(OverrideInvoker<,>).MakeGenericType(genericArguments);
                var invoker = (IOverrideInvoker)Activator.CreateInstance(invokerType, implementation)!;
                var key = (invoker.SourceType, invoker.ResultType, invoker.Key);

                if (!overrides.TryAdd(key, invoker))
                {
                    throw new InvalidOperationException(
                        $"Duplicate override '{key.Key}' for '{key.SourceType.Name}' " +
                        $"in '{assembly.GetName().Name}'.");
                }
            }
        }

        return new ParserDispatcher(parsers, overrides);
    }

    public static IReadOnlyList<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            var loaderMessages = string.Join(
                Environment.NewLine,
                exception.LoaderExceptions.Where(item => item is not null)
                    .Select(item => item!.Message));

            throw new InvalidOperationException(
                $"Unable to inspect plugin '{assembly.Location}'.{Environment.NewLine}{loaderMessages}",
                exception);
        }
    }
}
