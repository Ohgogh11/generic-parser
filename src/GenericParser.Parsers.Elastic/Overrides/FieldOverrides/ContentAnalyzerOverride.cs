using System.Text.Json;
using GenericParser.Contracts.Modules.Queries.FieldQueries;
using GenericParser.Contracts.Parsing;
using GenericParser.Contracts.Schemas;
using GenericParser.Parsers.Elastic.TargetModel;

namespace GenericParser.Parsers.Elastic.Overrides.FieldOverrides;

public sealed class ContentAnalyzerOverride
    : IClassParserOverride<ContentField, ElasticQueryNode>
{
    public string Key => "content.analyzer";

    public async ValueTask<ParserValidationResult> ValidateAsync(
        ContentField source,
        ParserContext context,
        JsonElement? options,
        ParserValidationNext<ContentField> next,
        CancellationToken cancellationToken)
    {
        var baseValidation = await next(source, context, cancellationToken);
        var issues = baseValidation.Issues.ToList();

        if (!TryReadAnalyzer(options, out _, out var optionError))
        {
            issues.Add(new ParserIssue(
                "analyzer_option_invalid",
                optionError,
                context.Property("field").Path));
        }

        if (context.Fields.TryGetValue(source.Field, out var definition) &&
            definition is ContentFieldDefinition
            {
                MatchMode: ContentMatchMode.Exact
            })
        {
            issues.Add(new ParserIssue(
                "analyzer_match_mode_unsupported",
                "An analyzer cannot be applied to an Exact content match.",
                context.Property("field").Path));
        }

        return new ParserValidationResult(issues);
    }

    public async ValueTask<ElasticQueryNode> ParseAsync(
        ContentField source,
        ParserContext context,
        JsonElement? options,
        ParserParseNext<ContentField, ElasticQueryNode> next,
        CancellationToken cancellationToken)
    {
        if (!TryReadAnalyzer(options, out var analyzer, out var optionError))
        {
            throw new InvalidOperationException(optionError);
        }

        var parsed = await next(source, context, cancellationToken);
        return parsed.WithAnalyzer(analyzer);
    }

    private static bool TryReadAnalyzer(
        JsonElement? options,
        out string analyzer,
        out string error)
    {
        analyzer = string.Empty;

        if (options is not { ValueKind: JsonValueKind.Object } objectOptions)
        {
            error = "Override 'content.analyzer' requires an options object.";
            return false;
        }

        if (!objectOptions.TryGetProperty("analyzer", out var analyzerElement) ||
            analyzerElement.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(analyzerElement.GetString()))
        {
            error = "Override 'content.analyzer' requires a non-empty string option named 'analyzer'.";
            return false;
        }

        analyzer = analyzerElement.GetString()!;
        error = string.Empty;
        return true;
    }
}
