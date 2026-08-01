namespace GenericParser.Contracts.Modules.Terms;

public sealed record NumberTerm(
    decimal? Value) : Term(TermType.NumberTerm);
