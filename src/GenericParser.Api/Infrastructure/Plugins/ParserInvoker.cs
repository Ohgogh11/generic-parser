using GenericParser.Contracts.Parsing;

namespace GenericParser.Api.Infrastructure.Plugins;

internal sealed class ParserInvoker<TSource, TResult>(
    IClassParser<TSource, TResult> parser) : IParserInvoker
{
    public Type SourceType => typeof(TSource);

    public Type ResultType => typeof(TResult);

    public ValueTask<ParserValidationResult> ValidateAsync(
        object source,
        ParserContext context,
        CancellationToken cancellationToken) =>
        parser.ValidateAsync((TSource)source, context, cancellationToken);

    public async ValueTask<object> ParseAsync(
        object source,
        ParserContext context,
        CancellationToken cancellationToken) =>
        (await parser.ParseAsync((TSource)source, context, cancellationToken))!;
}
