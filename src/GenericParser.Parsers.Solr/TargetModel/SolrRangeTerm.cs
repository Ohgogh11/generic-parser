namespace GenericParser.Parsers.Solr.TargetModel;

public sealed record SolrRangeTerm(
    string LowerBound,
    string UpperBound,
    bool IncludeLower,
    bool IncludeUpper);
