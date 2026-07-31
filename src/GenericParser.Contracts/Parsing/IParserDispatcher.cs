namespace GenericParser.Contracts.Parsing;

public interface IParserDispatcher
{
    ValueTask<ParserValidationResult> ValidateAsync<TResult>(
        object source,
        ParserContext context,
        CancellationToken cancellationToken);

    ValueTask<TResult> ParseAsync<TResult>(
        object source,
        ParserContext context,
        CancellationToken cancellationToken);
}
