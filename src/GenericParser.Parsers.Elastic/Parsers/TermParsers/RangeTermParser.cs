using GenericParser.Contracts.Modules.Terms;
using GenericParser.Contracts.Parsing;
using GenericParser.Parsers.Elastic.TargetModel;

namespace GenericParser.Parsers.Elastic.Parsers.TermParsers;

public sealed class RangeTermParser : IClassParser<RangeTerm, ElasticRangeValue>
{
    public ValueTask<ParserValidationResult> ValidateAsync(
        RangeTerm source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (source.Lower is null && source.Upper is null)
        {
            return ValueTask.FromResult(ParserValidationResult.Error(
                "range_bounds_required",
                "A range term must define at least one bound.",
                context.Path));
        }

        if (source.Lower > source.Upper)
        {
            return ValueTask.FromResult(ParserValidationResult.Error(
                "range_bounds_invalid",
                "A range lower bound cannot be greater than its upper bound.",
                context.Path));
        }

        if (source.Lower == source.Upper &&
            (!source.IncludeLower || !source.IncludeUpper))
        {
            return ValueTask.FromResult(ParserValidationResult.Error(
                "range_empty",
                "Equal range bounds must both be inclusive.",
                context.Path));
        }

        return ValueTask.FromResult(ParserValidationResult.Valid);
    }

    public ValueTask<ElasticRangeValue> ParseAsync(
        RangeTerm source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return ValueTask.FromResult(new ElasticRangeValue(
            source.Lower,
            source.Upper,
            source.IncludeLower,
            source.IncludeUpper));
    }
}
