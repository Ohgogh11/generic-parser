namespace GenericParser.Contracts.Parsing;

public interface IClassParser<TSource, TResult>
{
    ValueTask<ParserValidationResult> ValidateAsync(
        TSource source,
        ParserContext context,
        CancellationToken cancellationToken);

    ValueTask<TResult> ParseAsync(
        TSource source,
        ParserContext context,
        CancellationToken cancellationToken);
}
