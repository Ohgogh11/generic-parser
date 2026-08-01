namespace GenericParser.Contracts.Modules.Terms;

public sealed record RangeTerm(
    decimal? Lower = null,
    decimal? Upper = null,
    bool IncludeLower = true,
    bool IncludeUpper = true) : Term(TermType.RangeTerm);
