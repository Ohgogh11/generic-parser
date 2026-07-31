using GenericParser.Contracts.Modules.Queries.FieldQueries;
using GenericParser.Contracts.Parsing;
using GenericParser.Contracts.Schemas;

namespace GenericParser.Parsers.Solr.Parsers;

internal static class SolrFieldMappingResolver
{
    public static ParserValidationResult ValidateContent(
        ContentField source,
        ParserContext context)
    {
        var issues = new List<ParserIssue>();

        if (string.IsNullOrWhiteSpace(source.Field))
        {
            issues.Add(new ParserIssue(
                "field.name_required",
                "A field query must specify a field name.",
                context.Property("field").Path));

            return new ParserValidationResult(issues);
        }

        if (!context.Fields.TryGetValue(source.Field, out var fieldDefinition))
        {
            issues.Add(new ParserIssue(
                "field.not_defined",
                $"Field '{source.Field}' is not defined in the active schema.",
                context.Property("field").Path));

            return new ParserValidationResult(issues);
        }

        if (fieldDefinition is not ContentFieldDefinition contentDefinition)
        {
            issues.Add(new ParserIssue(
                "field.type_mismatch",
                $"Field '{source.Field}' is not configured as a Content field.",
                context.Property("type").Path));

            return new ParserValidationResult(issues);
        }

        if (!Enum.IsDefined(contentDefinition.MatchMode))
        {
            issues.Add(new ParserIssue(
                "field.match_mode_invalid",
                $"Field '{source.Field}' has an unsupported content match mode.",
                context.Property("field").Path));
        }

        if (contentDefinition.Parsers is null ||
            !contentDefinition.Parsers.TryGetValue(context.TargetId, out var mapping))
        {
            issues.Add(new ParserIssue(
                "field.target_mapping_missing",
                $"Field '{source.Field}' has no mapping for parser '{context.TargetId}'.",
                context.Property("field").Path));

            return new ParserValidationResult(issues);
        }

        if (mapping.Fields is null || mapping.Fields.Count == 0)
        {
            issues.Add(new ParserIssue(
                "field.target_fields_required",
                $"Field '{source.Field}' must map to at least one Solr field.",
                context.Property("field").Path));
        }
        else
        {
            foreach (var targetField in mapping.Fields)
            {
                if (string.IsNullOrWhiteSpace(targetField) || !IsSafeFieldName(targetField))
                {
                    issues.Add(new ParserIssue(
                        "field.target_field_invalid",
                        $"'{targetField}' is not a safe Solr field name.",
                        context.Property("field").Path));
                }
            }
        }

        return new ParserValidationResult(issues);
    }

    public static (ContentFieldDefinition Definition, ParserFieldMapping Mapping) ResolveContent(
        ContentField source,
        ParserContext context)
    {
        if (!context.Fields.TryGetValue(source.Field, out var fieldDefinition) ||
            fieldDefinition is not ContentFieldDefinition contentDefinition ||
            contentDefinition.Parsers is null ||
            !contentDefinition.Parsers.TryGetValue(context.TargetId, out var mapping))
        {
            throw new InvalidOperationException(
                $"Field '{source.Field}' is not a valid content field for parser '{context.TargetId}'.");
        }

        return (contentDefinition, mapping);
    }

    private static bool IsSafeFieldName(string value)
    {
        if (!(char.IsLetter(value[0]) || value[0] == '_'))
        {
            return false;
        }

        return value.All(character =>
            char.IsLetterOrDigit(character) || character is '_' or '-' or '.');
    }
}
