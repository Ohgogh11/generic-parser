using GenericParser.Api.Modules.Parsing.Models;
using GenericParser.Contracts.Modules.Queries;
using GenericParser.Contracts.Modules.Queries.FieldQueries;

namespace GenericParser.Api.Modules.Parsing.Validation;

public static class ParseConditionsRequestValidator
{
    public static IReadOnlyList<ParseConditionsRequestValidationError> Validate(
        ParseConditionsRequest request)
    {
        var errors = new List<ParseConditionsRequestValidationError>();

        ValidateSchema(request, errors);
        ValidateConditions(request, errors);
        ValidateRequestedParsers(request, errors);

        return errors;
    }

    private static void ValidateSchema(
        ParseConditionsRequest request,
        ICollection<ParseConditionsRequestValidationError> errors)
    {
        if (request.Schema is null)
        {
            AddRequired(errors, "schema");
            return;
        }

        if (string.IsNullOrWhiteSpace(request.Schema.Id))
        {
            AddRequired(errors, "schema.id");
        }

        if (string.IsNullOrWhiteSpace(request.Schema.Version))
        {
            AddRequired(errors, "schema.version");
        }
    }

    private static void ValidateConditions(
        ParseConditionsRequest request,
        ICollection<ParseConditionsRequestValidationError> errors)
    {
        if (request.Conditions is null)
        {
            AddRequired(errors, "conditions");
            return;
        }

        const string queryGroupsPath = "conditions.queryGroups";
        if (request.Conditions.QueryGroups is null)
        {
            AddRequired(errors, queryGroupsPath);
            return;
        }

        if (request.Conditions.QueryGroups.Count == 0)
        {
            AddNonEmpty(errors, queryGroupsPath);
            return;
        }

        for (var index = 0; index < request.Conditions.QueryGroups.Count; index++)
        {
            var queryGroupPath = $"{queryGroupsPath}[{index}]";
            var queryGroup = request.Conditions.QueryGroups[index];
            if (queryGroup is null)
            {
                AddRequired(errors, queryGroupPath);
                continue;
            }

            ValidateQuery(queryGroup.Query, $"{queryGroupPath}.query", errors);
        }
    }

    private static void ValidateQuery(
        Query? query,
        string path,
        ICollection<ParseConditionsRequestValidationError> errors)
    {
        if (query is null)
        {
            AddRequired(errors, path);
            return;
        }

        switch (query)
        {
            case SubQuery subQuery:
                ValidateSubQuery(subQuery, path, errors);
                break;
            case ContentField contentField:
                ValidateContentField(contentField, path, errors);
                break;
            case NestedField nestedField:
                ValidateNestedField(nestedField, path, errors);
                break;
            case NumberField numberField:
                ValidateNumberField(numberField, path, errors);
                break;
            case RangeField rangeField:
                ValidateRangeField(rangeField, path, errors);
                break;
            default:
                errors.Add(new ParseConditionsRequestValidationError(
                    path,
                    $"Unsupported query type '{query.GetType().Name}'."));
                break;
        }
    }

    private static void ValidateSubQuery(
        SubQuery subQuery,
        string path,
        ICollection<ParseConditionsRequestValidationError> errors)
    {
        if (!Enum.IsDefined(subQuery.Relation))
        {
            errors.Add(new ParseConditionsRequestValidationError(
                $"{path}.relation",
                "The relation property must be AND or OR."));
        }

        var queriesPath = $"{path}.queries";
        if (subQuery.Queries is null)
        {
            AddRequired(errors, queriesPath);
            return;
        }

        if (subQuery.Queries.Count == 0)
        {
            AddNonEmpty(errors, queriesPath);
            return;
        }

        for (var index = 0; index < subQuery.Queries.Count; index++)
        {
            ValidateQuery(subQuery.Queries[index], $"{queriesPath}[{index}]", errors);
        }
    }

    private static void ValidateContentField(
        ContentField field,
        string path,
        ICollection<ParseConditionsRequestValidationError> errors)
    {
        ValidateFieldName(field, path, errors);

        var termsPath = $"{path}.terms";
        if (!ValidateTerms(field.Terms, termsPath, errors))
        {
            return;
        }

        for (var index = 0; index < field.Terms.Count; index++)
        {
            var termPath = $"{termsPath}[{index}]";
            var term = field.Terms[index];
            if (term is null)
            {
                AddRequired(errors, termPath);
            }
            else if (string.IsNullOrWhiteSpace(term.Value))
            {
                AddRequired(errors, $"{termPath}.value");
            }
        }
    }

    private static void ValidateNestedField(
        NestedField field,
        string path,
        ICollection<ParseConditionsRequestValidationError> errors)
    {
        ValidateFieldName(field, path, errors);

        var termsPath = $"{path}.terms";
        if (!ValidateTerms(field.Terms, termsPath, errors))
        {
            return;
        }

        for (var index = 0; index < field.Terms.Count; index++)
        {
            ValidateQuery(field.Terms[index], $"{termsPath}[{index}]", errors);
        }
    }

    private static void ValidateNumberField(
        NumberField field,
        string path,
        ICollection<ParseConditionsRequestValidationError> errors)
    {
        ValidateFieldName(field, path, errors);

        var termsPath = $"{path}.terms";
        if (!ValidateTerms(field.Terms, termsPath, errors))
        {
            return;
        }

        for (var index = 0; index < field.Terms.Count; index++)
        {
            var termPath = $"{termsPath}[{index}]";
            var term = field.Terms[index];
            if (term is null)
            {
                AddRequired(errors, termPath);
            }
            else if (term.Value is null)
            {
                AddRequired(errors, $"{termPath}.value");
            }
        }
    }

    private static void ValidateRangeField(
        RangeField field,
        string path,
        ICollection<ParseConditionsRequestValidationError> errors)
    {
        ValidateFieldName(field, path, errors);

        var termsPath = $"{path}.terms";
        if (!ValidateTerms(field.Terms, termsPath, errors))
        {
            return;
        }

        for (var index = 0; index < field.Terms.Count; index++)
        {
            if (field.Terms[index] is null)
            {
                AddRequired(errors, $"{termsPath}[{index}]");
            }
        }
    }

    private static void ValidateFieldName(
        FieldQuery field,
        string path,
        ICollection<ParseConditionsRequestValidationError> errors)
    {
        if (string.IsNullOrWhiteSpace(field.Field))
        {
            AddRequired(errors, $"{path}.field");
        }
    }

    private static bool ValidateTerms<TTerm>(
        IReadOnlyList<TTerm>? terms,
        string path,
        ICollection<ParseConditionsRequestValidationError> errors)
    {
        if (terms is null)
        {
            AddRequired(errors, path);
            return false;
        }

        if (terms.Count == 0)
        {
            AddNonEmpty(errors, path);
            return false;
        }

        return true;
    }

    private static void ValidateRequestedParsers(
        ParseConditionsRequest request,
        ICollection<ParseConditionsRequestValidationError> errors)
    {
        if (request.Parsers is null)
        {
            return;
        }

        for (var index = 0; index < request.Parsers.Count; index++)
        {
            if (string.IsNullOrWhiteSpace(request.Parsers[index]))
            {
                AddRequired(errors, $"parsers[{index}]");
            }
        }
    }

    private static void AddRequired(
        ICollection<ParseConditionsRequestValidationError> errors,
        string path) =>
        errors.Add(new ParseConditionsRequestValidationError(
            path,
            $"The {GetPropertyName(path)} property is required."));

    private static void AddNonEmpty(
        ICollection<ParseConditionsRequestValidationError> errors,
        string path) =>
        errors.Add(new ParseConditionsRequestValidationError(
            path,
            $"The {GetPropertyName(path)} collection must contain at least one item."));

    private static string GetPropertyName(string path)
    {
        var propertyName = path[(path.LastIndexOf('.') + 1)..];
        var indexStart = propertyName.IndexOf('[');
        return indexStart < 0 ? propertyName : propertyName[..indexStart];
    }
}

public sealed record ParseConditionsRequestValidationError(
    string Path,
    string Message);
