using System.Globalization;
using System.Text.Json;
using GenericParser.Contracts.Modules.Queries.FieldQueries;
using GenericParser.Contracts.Parsing;
using GenericParser.Parsers.Solr.TargetModel;

namespace GenericParser.Parsers.Solr.Overrides.FieldOverrides;

public sealed class ContentBoostOverride : IClassParserOverride<ContentField, SolrQueryNode>
{
    public string Key => "content.boost";

    public async ValueTask<ParserValidationResult> ValidateAsync(
        ContentField source,
        ParserContext context,
        JsonElement? options,
        ParserValidationNext<ContentField> next,
        CancellationToken cancellationToken)
    {
        var defaultValidation = await next(source, context, cancellationToken)
            .ConfigureAwait(false);

        if (!TryReadBoost(options, out _))
        {
            return defaultValidation.Add(new ParserIssue(
                "solr.override.boost_invalid",
                "The content.boost override requires a finite, positive numeric 'boost' option.",
                context.Property("field").Path));
        }

        return defaultValidation;
    }

    public async ValueTask<SolrQueryNode> ParseAsync(
        ContentField source,
        ParserContext context,
        JsonElement? options,
        ParserParseNext<ContentField, SolrQueryNode> next,
        CancellationToken cancellationToken)
    {
        var parsed = await next(source, context, cancellationToken).ConfigureAwait(false);

        if (!TryReadBoost(options, out var boost))
        {
            throw new InvalidOperationException(
                "The content.boost override must be validated before parsing.");
        }

        return new SolrQueryNode(
            $"({parsed.QueryText})^{boost.ToString(CultureInfo.InvariantCulture)}");
    }

    private static bool TryReadBoost(JsonElement? options, out decimal boost)
    {
        boost = default;

        return options is { ValueKind: JsonValueKind.Object } value &&
               value.TryGetProperty("boost", out var boostElement) &&
               boostElement.TryGetDecimal(out boost) &&
               boost > 0;
    }
}
