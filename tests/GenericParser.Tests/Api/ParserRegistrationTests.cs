using GenericParser.Api.Infrastructure.Parsing;
using GenericParser.Api.Modules.ParserCatalog;
using GenericParser.Api.Modules.ParserCatalog.DependencyInjection;
using GenericParser.Contracts.Modules;
using GenericParser.Contracts.Parsing;
using Microsoft.Extensions.DependencyInjection;

namespace GenericParser.Tests.Api;

public sealed class ParserRegistrationTests
{
    [Fact]
    public void DependencyInjection_RegistersCompleteIsolatedParserServices()
    {
        var services = new ServiceCollection();
        services.AddElasticParsers();
        services.AddSolrParsers();
        services.AddSingleton<ParserTargetCatalog>();
        using var provider = services.BuildServiceProvider();

        var elastic = provider.GetRequiredKeyedService<ParserService>("elastic");
        var solr = provider.GetRequiredKeyedService<ParserService>("solr");
        var catalog = provider.GetRequiredService<ParserTargetCatalog>();

        Assert.NotSame(elastic, solr);
        Assert.Equal(10, elastic.ParserCount);
        Assert.Equal(10, solr.ParserCount);
        Assert.Equal(1, elastic.OverrideCount);
        Assert.Equal(1, solr.OverrideCount);
        Assert.True(elastic.Contains<Conditions, TargetArtifact>());
        Assert.True(solr.Contains<Conditions, TargetArtifact>());
        Assert.Equal(new[] { "elastic", "solr" }, catalog.ParserIds);
    }
}
