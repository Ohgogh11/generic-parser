using GenericParser.Contracts.Modules.Terms;
using GenericParser.Contracts.Parsing;
using GenericParser.Parsers.Elastic.TargetModel;

namespace GenericParser.Parsers.Elastic.Parsers.TermParsers;

public sealed class NumberTermParser : IClassParser<NumberTerm, ElasticNumberValue>
{
    public ValueTask<ParserValidationResult> ValidateAsync(
        NumberTerm source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return ValueTask.FromResult(source.Value is null
            ? ParserValidationResult.Error(
                "number_term_value_required",
                "A number term value is required.",
                context.Property("value").Path)
            : ParserValidationResult.Valid);
    }

    public ValueTask<ElasticNumberValue> ParseAsync(
        NumberTerm source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return ValueTask.FromResult(new ElasticNumberValue(
            source.Value ?? throw new InvalidOperationException(
                "A number term was parsed without a value.")));
    }
}
