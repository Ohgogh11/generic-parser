using System.Text.Json.Serialization;

namespace GenericParser.Contracts.Modules.Terms;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(TextTerm), "Text")]
[JsonDerivedType(typeof(NumberTerm), "Number")]
[JsonDerivedType(typeof(RangeTerm), "Range")]
public abstract record Term;
