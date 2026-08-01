using GenericParser.Api.Infrastructure.Parsing;
using GenericParser.Contracts.Parsing;
using Microsoft.Extensions.DependencyInjection;
using ElasticConditionsParser = GenericParser.Parsers.Elastic.Parsers.ConditionsParser;
using ElasticContentAnalyzerOverride = GenericParser.Parsers.Elastic.Overrides.FieldOverrides.ContentAnalyzerOverride;
using ElasticContentFieldParser = GenericParser.Parsers.Elastic.Parsers.FieldParsers.ContentFieldParser;
using ElasticNestedFieldParser = GenericParser.Parsers.Elastic.Parsers.FieldParsers.NestedFieldParser;
using ElasticNumberFieldParser = GenericParser.Parsers.Elastic.Parsers.FieldParsers.NumberFieldParser;
using ElasticNumberTermParser = GenericParser.Parsers.Elastic.Parsers.TermParsers.NumberTermParser;
using ElasticQueryGroupParser = GenericParser.Parsers.Elastic.Parsers.QueryGroupParser;
using ElasticRangeFieldParser = GenericParser.Parsers.Elastic.Parsers.FieldParsers.RangeFieldParser;
using ElasticRangeTermParser = GenericParser.Parsers.Elastic.Parsers.TermParsers.RangeTermParser;
using ElasticSubQueryParser = GenericParser.Parsers.Elastic.Parsers.QueryParsers.SubQueryParser;
using ElasticTextTermParser = GenericParser.Parsers.Elastic.Parsers.TermParsers.TextTermParser;

namespace GenericParser.Api.Modules.ParserCatalog.DependencyInjection;

public static class ElasticParserServiceCollectionExtensions
{
    private const string TargetId = "elastic";

    private static readonly ParserDescriptor Descriptor = new(
        TargetId,
        "1.0.0");

    public static IServiceCollection AddElasticParsers(this IServiceCollection services)
    {
        services.AddSingleton<ElasticConditionsParser>();
        services.AddSingleton<ElasticQueryGroupParser>();
        services.AddSingleton<ElasticSubQueryParser>();
        services.AddSingleton<ElasticContentFieldParser>();
        services.AddSingleton<ElasticNestedFieldParser>();
        services.AddSingleton<ElasticNumberFieldParser>();
        services.AddSingleton<ElasticRangeFieldParser>();
        services.AddSingleton<ElasticTextTermParser>();
        services.AddSingleton<ElasticNumberTermParser>();
        services.AddSingleton<ElasticRangeTermParser>();
        services.AddSingleton<ElasticContentAnalyzerOverride>();

        services.AddKeyedSingleton<ParserService>(TargetId, static (provider, _) =>
            new ParserService(TargetId)
                .Register(provider.GetRequiredService<ElasticConditionsParser>())
                .Register(provider.GetRequiredService<ElasticQueryGroupParser>())
                .Register(provider.GetRequiredService<ElasticSubQueryParser>())
                .Register(provider.GetRequiredService<ElasticContentFieldParser>())
                .Register(provider.GetRequiredService<ElasticNestedFieldParser>())
                .Register(provider.GetRequiredService<ElasticNumberFieldParser>())
                .Register(provider.GetRequiredService<ElasticRangeFieldParser>())
                .Register(provider.GetRequiredService<ElasticTextTermParser>())
                .Register(provider.GetRequiredService<ElasticNumberTermParser>())
                .Register(provider.GetRequiredService<ElasticRangeTermParser>())
                .RegisterOverride(provider.GetRequiredService<ElasticContentAnalyzerOverride>())
                .CompleteRegistration());

        services.AddSingleton<ParserTarget>(static provider => new ParserTarget(
            Descriptor,
            provider.GetRequiredKeyedService<ParserService>(TargetId)));

        return services;
    }
}
