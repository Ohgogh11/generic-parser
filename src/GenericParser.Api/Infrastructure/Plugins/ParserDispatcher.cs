using GenericParser.Contracts.Modules.Queries.FieldQueries;
using GenericParser.Contracts.Parsing;

namespace GenericParser.Api.Infrastructure.Plugins;

internal sealed class ParserDispatcher(
    IReadOnlyDictionary<(Type Source, Type Result), IParserInvoker> parsers,
    IReadOnlyDictionary<(Type Source, Type Result, string Key), IOverrideInvoker> overrides)
    : IParserDispatcher
{
    public ValueTask<ParserValidationResult> ValidateAsync<TResult>(
        object source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        if (source is null)
        {
            return ValueTask.FromResult(ParserValidationResult.Error(
                "value_required",
                "A required query value is null.",
                context.Path));
        }

        if (!parsers.TryGetValue((source.GetType(), typeof(TResult)), out var parser))
        {
            return ValueTask.FromResult(ParserValidationResult.Error(
                "parser_not_supported",
                $"Target '{context.TargetId}' has no parser for '{source.GetType().Name}'.",
                context.Path));
        }

        UntypedValidationNext pipeline = parser.ValidateAsync;

        foreach (var configuredOverride in GetConfiguredOverrides(source, context).Reverse())
        {
            if (!overrides.TryGetValue(
                    (source.GetType(), typeof(TResult), configuredOverride.Key),
                    out var parserOverride))
            {
                return ValueTask.FromResult(ParserValidationResult.Error(
                    "parser_override_not_registered",
                    $"Override '{configuredOverride.Key}' is not registered for target " +
                    $"'{context.TargetId}' and type '{source.GetType().Name}'.",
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
        ArgumentNullException.ThrowIfNull(source);

        if (!parsers.TryGetValue((source.GetType(), typeof(TResult)), out var parser))
        {
            throw new InvalidOperationException(
                $"Target '{context.TargetId}' has no parser for '{source.GetType().Name}'.");
        }

        UntypedParseNext pipeline = parser.ParseAsync;

        foreach (var configuredOverride in GetConfiguredOverrides(source, context).Reverse())
        {
            if (!overrides.TryGetValue(
                    (source.GetType(), typeof(TResult), configuredOverride.Key),
                    out var parserOverride))
            {
                throw new InvalidOperationException(
                    $"Override '{configuredOverride.Key}' is not registered for target " +
                    $"'{context.TargetId}' and type '{source.GetType().Name}'.");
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

    internal bool Contains<TSource, TResult>() =>
        parsers.ContainsKey((typeof(TSource), typeof(TResult)));

    private static IReadOnlyList<Contracts.Schemas.ParserOverrideDefinition> GetConfiguredOverrides(
        object source,
        ParserContext context)
    {
        if (source is not FieldQuery field ||
            !context.Fields.TryGetValue(field.Field, out var definition) ||
            !definition.Parsers.TryGetValue(context.TargetId, out var mapping))
        {
            return Array.Empty<Contracts.Schemas.ParserOverrideDefinition>();
        }

        return mapping.EffectiveOverrides;
    }
}
