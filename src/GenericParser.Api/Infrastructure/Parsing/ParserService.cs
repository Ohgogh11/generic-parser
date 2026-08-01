using GenericParser.Contracts.Modules;
using GenericParser.Contracts.Modules.Queries.FieldQueries;
using GenericParser.Contracts.Parsing;

namespace GenericParser.Api.Infrastructure.Parsing;

public sealed class ParserService(string targetId) : IParserDispatcher
{
    private readonly Dictionary<(Type Source, Type Result), IParserInvoker> _parsers = [];
    private readonly Dictionary<(Type Source, Type Result, string Key), IOverrideInvoker> _overrides = [];
    private bool _registrationCompleted;

    public string TargetId { get; } = targetId;

    public int ParserCount => _parsers.Count;

    public int OverrideCount => _overrides.Count;

    internal ParserService Register<TSource, TResult>(
        IClassParser<TSource, TResult> parser)
    {
        EnsureRegistrationOpen();
        var invoker = new ParserInvoker<TSource, TResult>(parser);
        var key = (
            SourceType: typeof(TSource),
            ResultType: typeof(TResult));

        if (!_parsers.TryAdd(key, invoker))
        {
            throw new InvalidOperationException(
                $"Target '{TargetId}' has more than one parser for " +
                $"'{key.SourceType.Name}' to '{key.ResultType.Name}'.");
        }

        return this;
    }

    internal ParserService RegisterOverride<TSource, TResult>(
        IClassParserOverride<TSource, TResult> parserOverride)
    {
        EnsureRegistrationOpen();
        var invoker = new OverrideInvoker<TSource, TResult>(parserOverride);
        var key = (
            SourceType: typeof(TSource),
            ResultType: typeof(TResult),
            Key: parserOverride.Key);

        if (!_overrides.TryAdd(key, invoker))
        {
            throw new InvalidOperationException(
                $"Target '{TargetId}' has more than one override named '{key.Key}' " +
                $"for '{key.SourceType.Name}' to '{key.ResultType.Name}'.");
        }

        return this;
    }

    internal ParserService CompleteRegistration()
    {
        if (!Contains<Conditions, TargetArtifact>())
        {
            throw new InvalidOperationException(
                $"Target '{TargetId}' must register a Conditions parser producing TargetArtifact.");
        }

        _registrationCompleted = true;
        return this;
    }

    public ValueTask<ParserValidationResult> ValidateAsync<TResult>(
        object source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        EnsureReady(context);

        if (source is null)
        {
            return ValueTask.FromResult(ParserValidationResult.Error(
                "value_required",
                "A required query value is null.",
                context.Path));
        }

        if (!_parsers.TryGetValue((source.GetType(), typeof(TResult)), out var parser))
        {
            return ValueTask.FromResult(ParserValidationResult.Error(
                "parser_not_supported",
                $"Target '{TargetId}' has no parser for '{source.GetType().Name}'.",
                context.Path));
        }

        UntypedValidationNext pipeline = parser.ValidateAsync;

        foreach (var configuredOverride in GetConfiguredOverrides(source, context).Reverse())
        {
            if (!_overrides.TryGetValue(
                    (source.GetType(), typeof(TResult), configuredOverride.Key),
                    out var parserOverride))
            {
                return ValueTask.FromResult(ParserValidationResult.Error(
                    "parser_override_not_registered",
                    $"Override '{configuredOverride.Key}' is not registered for target " +
                    $"'{TargetId}' and type '{source.GetType().Name}'.",
                    context.Path));
            }

            var next = pipeline;
            pipeline = (value, parserContext, token) => parserOverride.ValidateAsync(
                value,
                parserContext,
                configuredOverride.Options,
                next,
                token);
        }

        return pipeline(source, context, cancellationToken);
    }

    public async ValueTask<TResult> ParseAsync<TResult>(
        object source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        EnsureReady(context);
        ArgumentNullException.ThrowIfNull(source);

        if (!_parsers.TryGetValue((source.GetType(), typeof(TResult)), out var parser))
        {
            throw new InvalidOperationException(
                $"Target '{TargetId}' has no parser for '{source.GetType().Name}'.");
        }

        UntypedParseNext pipeline = parser.ParseAsync;

        foreach (var configuredOverride in GetConfiguredOverrides(source, context).Reverse())
        {
            if (!_overrides.TryGetValue(
                    (source.GetType(), typeof(TResult), configuredOverride.Key),
                    out var parserOverride))
            {
                throw new InvalidOperationException(
                    $"Override '{configuredOverride.Key}' is not registered for target " +
                    $"'{TargetId}' and type '{source.GetType().Name}'.");
            }

            var next = pipeline;
            pipeline = (value, parserContext, token) => parserOverride.ParseAsync(
                value,
                parserContext,
                configuredOverride.Options,
                next,
                token);
        }

        return (TResult)await pipeline(source, context, cancellationToken);
    }

    public bool Contains<TSource, TResult>() =>
        _parsers.ContainsKey((typeof(TSource), typeof(TResult)));

    private void EnsureRegistrationOpen()
    {
        if (_registrationCompleted)
        {
            throw new InvalidOperationException(
                $"Parser registration for target '{TargetId}' is already complete.");
        }
    }

    private void EnsureReady(ParserContext context)
    {
        if (!_registrationCompleted)
        {
            throw new InvalidOperationException(
                $"Parser registration for target '{TargetId}' is incomplete.");
        }

        if (!string.Equals(TargetId, context.TargetId, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Parser service '{TargetId}' cannot process context for '{context.TargetId}'.");
        }
    }

    private static IReadOnlyList<Contracts.Schemas.ParserOverrideDefinition> GetConfiguredOverrides(
        object source,
        ParserContext context)
    {
        if (source is not FieldQuery field ||
            !context.Fields.TryGetValue(field.Field, out var definition) ||
            !definition.Parsers.TryGetValue(context.TargetId, out var mapping))
        {
            return [];
        }

        return mapping.EffectiveOverrides;
    }
}
