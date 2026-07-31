using System.Text.Json.Serialization;

namespace GenericParser.Contracts.Modules.Terms;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(TextTerm), "Text")]
public abstract record Term;
