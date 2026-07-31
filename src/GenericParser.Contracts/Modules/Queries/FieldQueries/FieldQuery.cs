using System.Text.Json.Serialization;

namespace GenericParser.Contracts.Modules.Queries.FieldQueries;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(ContentField), "Content")]
[JsonDerivedType(typeof(NestedField), "Nested")]
[JsonDerivedType(typeof(NumberField), "Number")]
[JsonDerivedType(typeof(RangeField), "Range")]
public abstract record FieldQuery(string Field) : Query;

public abstract record FieldQuery<TItem>(
    string Field,
    IReadOnlyList<TItem> Terms) : FieldQuery(Field);
