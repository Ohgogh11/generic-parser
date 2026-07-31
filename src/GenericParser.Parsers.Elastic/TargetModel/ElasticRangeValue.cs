namespace GenericParser.Parsers.Elastic.TargetModel;

public sealed record ElasticRangeValue(
    decimal? Lower,
    decimal? Upper,
    bool IncludeLower,
    bool IncludeUpper);
