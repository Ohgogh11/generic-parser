using System.Globalization;
using GenericParser.Contracts.Modules.Terms;
using GenericParser.Contracts.Parsing;
using GenericParser.Parsers.Solr.TargetModel;

namespace GenericParser.Parsers.Solr.Parsers.TermParsers;

public sealed class RangeTermParser : IClassParser<RangeTerm, SolrRangeTerm>
{
    public ValueTask<ParserValidationResult> ValidateAsync(
        RangeTerm source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        if (source.Lower is null && source.Upper is null)
        {
            return ValueTask.FromResult(ParserValidationResult.Error(
                "range_term.bounds_required",
                "A range term must specify at least one bound.",
                context.Path));
        }

        if (source.Lower > source.Upper)
        {
            return ValueTask.FromResult(ParserValidationResult.Error(
                "range_term.bounds_order_invalid",
                "A range term's lower bound cannot be greater than its upper bound.",
                context.Path));
        }

        if (source.Lower == source.Upper &&
            source.Lower is not null &&
            (!source.IncludeLower || !source.IncludeUpper))
        {
            return ValueTask.FromResult(ParserValidationResult.Error(
                "range_term.empty",
                "Equal range bounds must both be inclusive.",
                context.Path));
        }

        return ValueTask.FromResult(ParserValidationResult.Valid);
    }

    public ValueTask<SolrRangeTerm> ParseAsync(
        RangeTerm source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        if (source.Lower is null && source.Upper is null)
        {
            return ValueTask.FromException<SolrRangeTerm>(new InvalidOperationException(
                "A range term must be validated before parsing."));
        }

        return ValueTask.FromResult(new SolrRangeTerm(
            FormatBound(source.Lower),
            FormatBound(source.Upper),
            source.IncludeLower,
            source.IncludeUpper));
    }

    private static string FormatBound(decimal? value) =>
        value?.ToString("G29", CultureInfo.InvariantCulture) ?? "*";
}
