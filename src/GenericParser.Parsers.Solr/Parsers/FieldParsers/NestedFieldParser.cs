using GenericParser.Contracts.Modules.Queries.FieldQueries;
using GenericParser.Contracts.Parsing;
using GenericParser.Parsers.Solr.TargetModel;

namespace GenericParser.Parsers.Solr.Parsers.FieldParsers;

public sealed class NestedFieldParser : IClassParser<NestedField, SolrQueryNode>
{
    public ValueTask<ParserValidationResult> ValidateAsync(
        NestedField source,
        ParserContext context,
        CancellationToken cancellationToken) =>
        ValueTask.FromResult(ParserValidationResult.Error(
            "solr.nested_field_unsupported",
            "Solr parsing does not support Nested fields.",
            context.Path));

    public ValueTask<SolrQueryNode> ParseAsync(
        NestedField source,
        ParserContext context,
        CancellationToken cancellationToken) =>
        ValueTask.FromException<SolrQueryNode>(new NotSupportedException(
            "Solr parsing does not support Nested fields. Validate the target before parsing."));
}
