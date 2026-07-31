using GenericParser.Contracts.Parsing;
using GenericParser.Contracts.Schemas;

namespace GenericParser.Parsers.Elastic.Parsers;

internal static class ElasticParserValidation
{
    public static void ValidateTargetMapping(
        string field,
        FieldDefinition definition,
        ParserContext context,
        ICollection<ParserIssue> issues)
    {
        if (!definition.Parsers.TryGetValue(context.TargetId, out var mapping))
        {
            issues.Add(new ParserIssue(
                "target_mapping_missing",
                $"Field '{field}' has no mapping for parser '{context.TargetId}'.",
                context.Property("field").Path));
            return;
        }

        if (mapping.Fields is null || mapping.Fields.Count == 0)
        {
            issues.Add(new ParserIssue(
                "target_fields_empty",
                $"Field '{field}' must map to at least one Elasticsearch field.",
                context.Property("field").Path));
            return;
        }

        for (var index = 0; index < mapping.Fields.Count; index++)
        {
            if (string.IsNullOrWhiteSpace(mapping.Fields[index]))
            {
                issues.Add(new ParserIssue(
                    "target_field_empty",
                    $"Elasticsearch mapping {index} for field '{field}' is empty.",
                    context.Property("field").Path));
            }
        }
    }

    public static (TDefinition Definition, ParserFieldMapping Mapping) GetField<TDefinition>(
        string field,
        ParserContext context)
        where TDefinition : FieldDefinition
    {
        if (!context.Fields.TryGetValue(field, out var rawDefinition) ||
            rawDefinition is not TDefinition definition ||
            !definition.Parsers.TryGetValue(context.TargetId, out var mapping) ||
            mapping.Fields is null ||
            mapping.Fields.Count == 0)
        {
            throw new InvalidOperationException(
                $"Field '{field}' was parsed without a valid {context.TargetId} schema mapping.");
        }

        return (definition, mapping);
    }
}
