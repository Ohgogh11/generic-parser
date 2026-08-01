using GenericParser.Contracts.Parsing;

namespace GenericParser.Api.Infrastructure.Parsing;

internal interface IParserInvoker
{
    ValueTask<ParserValidationResult> ValidateAsync(
        object source,
        ParserContext context,
        CancellationToken cancellationToken);

    ValueTask<object> ParseAsync(
        object source,
        ParserContext context,
        CancellationToken cancellationToken);
}
