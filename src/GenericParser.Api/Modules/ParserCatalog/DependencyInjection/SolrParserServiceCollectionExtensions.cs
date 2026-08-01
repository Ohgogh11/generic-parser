using GenericParser.Api.Infrastructure.Parsing;
using GenericParser.Contracts.Parsing;
using Microsoft.Extensions.DependencyInjection;
using SolrConditionsParser = GenericParser.Parsers.Solr.Parsers.ConditionsParser;
using SolrContentBoostOverride = GenericParser.Parsers.Solr.Overrides.FieldOverrides.ContentBoostOverride;
using SolrContentFieldParser = GenericParser.Parsers.Solr.Parsers.FieldParsers.ContentFieldParser;
using SolrNestedFieldParser = GenericParser.Parsers.Solr.Parsers.FieldParsers.NestedFieldParser;
using SolrNumberFieldParser = GenericParser.Parsers.Solr.Parsers.FieldParsers.NumberFieldParser;
using SolrNumberTermParser = GenericParser.Parsers.Solr.Parsers.TermParsers.NumberTermParser;
using SolrQueryGroupParser = GenericParser.Parsers.Solr.Parsers.QueryGroupParser;
using SolrRangeFieldParser = GenericParser.Parsers.Solr.Parsers.FieldParsers.RangeFieldParser;
using SolrRangeTermParser = GenericParser.Parsers.Solr.Parsers.TermParsers.RangeTermParser;
using SolrSubQueryParser = GenericParser.Parsers.Solr.Parsers.QueryParsers.SubQueryParser;
using SolrTextTermParser = GenericParser.Parsers.Solr.Parsers.TermParsers.TextTermParser;

namespace GenericParser.Api.Modules.ParserCatalog.DependencyInjection;

public static class SolrParserServiceCollectionExtensions
{
    private const string TargetId = "solr";

    private static readonly ParserDescriptor Descriptor = new(
        TargetId,
        "1.0.0");

    public static IServiceCollection AddSolrParsers(this IServiceCollection services)
    {
        services.AddSingleton<SolrConditionsParser>();
        services.AddSingleton<SolrQueryGroupParser>();
        services.AddSingleton<SolrSubQueryParser>();
        services.AddSingleton<SolrContentFieldParser>();
        services.AddSingleton<SolrNestedFieldParser>();
        services.AddSingleton<SolrNumberFieldParser>();
        services.AddSingleton<SolrRangeFieldParser>();
        services.AddSingleton<SolrTextTermParser>();
        services.AddSingleton<SolrNumberTermParser>();
        services.AddSingleton<SolrRangeTermParser>();
        services.AddSingleton<SolrContentBoostOverride>();

        services.AddKeyedSingleton<ParserService>(TargetId, static (provider, _) =>
            new ParserService(TargetId)
                .Register(provider.GetRequiredService<SolrConditionsParser>())
                .Register(provider.GetRequiredService<SolrQueryGroupParser>())
                .Register(provider.GetRequiredService<SolrSubQueryParser>())
                .Register(provider.GetRequiredService<SolrContentFieldParser>())
                .Register(provider.GetRequiredService<SolrNestedFieldParser>())
                .Register(provider.GetRequiredService<SolrNumberFieldParser>())
                .Register(provider.GetRequiredService<SolrRangeFieldParser>())
                .Register(provider.GetRequiredService<SolrTextTermParser>())
                .Register(provider.GetRequiredService<SolrNumberTermParser>())
                .Register(provider.GetRequiredService<SolrRangeTermParser>())
                .RegisterOverride(provider.GetRequiredService<SolrContentBoostOverride>())
                .CompleteRegistration());

        services.AddSingleton<ParserTarget>(static provider => new ParserTarget(
            Descriptor,
            provider.GetRequiredKeyedService<ParserService>(TargetId)));

        return services;
    }
}
