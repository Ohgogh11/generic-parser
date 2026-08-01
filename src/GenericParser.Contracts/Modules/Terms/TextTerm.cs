namespace GenericParser.Contracts.Modules.Terms;

public sealed record TextTerm(string Value) : Term(TermType.TextTerm);
