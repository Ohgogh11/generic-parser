using System.Globalization;
using GenericParser.Contracts.Modules.Terms;
using GenericParser.Contracts.Parsing;
using GenericParser.Parsers.Solr.TargetModel;

namespace GenericParser.Parsers.Solr.Parsers.TermParsers;

public sealed class NumberTermParser : IClassParser<NumberTerm, SolrNumberTerm>
{
    public ValueTask<ParserValidationResult> ValidateAsync(
        NumberTerm source,
        ParserContext context,
        CancellationToken cancellationToken) =>
        ValueTask.FromResult(source.Value is null
            ? ParserValidationResult.Error(
                "number_term.value_required",
                "A number term must contain a value.",
                context.Property("value").Path)
            : ParserValidationResult.Valid);

    public ValueTask<SolrNumberTerm> ParseAsync(
        NumberTerm source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        if (source.Value is not { } value)
        {
            return ValueTask.FromException<SolrNumberTerm>(new InvalidOperationException(
                "A number term must be validated before parsing."));
        }

        return ValueTask.FromResult(new SolrNumberTerm(
            value.ToString("G29", CultureInfo.InvariantCulture)));
    }
}
