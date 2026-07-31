using System.Text.Json;
using GenericParser.Contracts.Parsing;

namespace GenericParser.Api.Infrastructure.Plugins;

internal sealed class OverrideInvoker<TSource, TResult>(
    IClassParserOverride<TSource, TResult> parserOverride) : IOverrideInvoker
{
    public string Key => parserOverride.Key;

    public Type SourceType => typeof(TSource);

    public Type ResultType => typeof(TResult);

    public ValueTask<ParserValidationResult> ValidateAsync(
        object source,
        ParserContext context,
        JsonElement? options,
        UntypedValidationNext next,
        CancellationToken cancellationToken)
    {
        ValueTask<ParserValidationResult> TypedNext(
            TSource typedSource,
            ParserContext typedContext,
            CancellationToken token) => next(typedSource!, typedContext, token);

        return parserOverride.ValidateAsync(
            (TSource)source,
            context,
            options,
            TypedNext,
            cancellationToken);
    }

    public async ValueTask<object> ParseAsync(
        object source,
        ParserContext context,
        JsonElement? options,
        UntypedParseNext next,
        CancellationToken cancellationToken)
    {
        async ValueTask<TResult> TypedNext(
            TSource typedSource,
            ParserContext typedContext,
            CancellationToken token) =>
            (TResult)await next(typedSource!, typedContext, token);

        return (await parserOverride.ParseAsync(
            (TSource)source,
            context,
            options,
            TypedNext,
            cancellationToken))!;
    }
}
