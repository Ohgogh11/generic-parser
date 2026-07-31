using System.Text;
using GenericParser.Contracts.Modules.Terms;
using GenericParser.Contracts.Parsing;
using GenericParser.Parsers.Solr.TargetModel;

namespace GenericParser.Parsers.Solr.Parsers.TermParsers;

public sealed class TextTermParser : IClassParser<TextTerm, SolrTextTerm>
{
    public ValueTask<ParserValidationResult> ValidateAsync(
        TextTerm source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        var validation = string.IsNullOrWhiteSpace(source.Value)
            ? ParserValidationResult.Error(
                "text_term.value_required",
                "A text term value cannot be empty.",
                context.Property("value").Path)
            : ParserValidationResult.Valid;

        return ValueTask.FromResult(validation);
    }

    public ValueTask<SolrTextTerm> ParseAsync(
        TextTerm source,
        ParserContext context,
        CancellationToken cancellationToken) =>
        ValueTask.FromResult(new SolrTextTerm(EscapeQueryValue(source.Value)));

    private static string EscapeQueryValue(string value)
    {
        var escaped = new StringBuilder(value.Length);

        foreach (var character in value)
        {
            if (char.IsWhiteSpace(character) || character is
                '+' or '-' or '!' or '(' or ')' or ':' or '^' or '[' or ']' or
                '"' or '{' or '}' or '~' or '*' or '?' or '\\' or '/' or '&' or '|')
            {
                escaped.Append('\\');
            }

            escaped.Append(character);
        }

        return escaped.ToString();
    }
}
