using System.Text.Json.Serialization;

namespace GenericParser.Contracts.Modules.Queries.FieldQueries;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(ContentField), nameof(QueryType.ContentField))]
[JsonDerivedType(typeof(NestedField), nameof(QueryType.NestedField))]
[JsonDerivedType(typeof(NumberField), nameof(QueryType.NumberField))]
[JsonDerivedType(typeof(RangeField), nameof(QueryType.RangeField))]
public abstract record FieldQuery(string Field) : Query;

public abstract record FieldQuery<TItem>(
    string Field,
    IReadOnlyList<TItem> Terms) : FieldQuery(Field);
