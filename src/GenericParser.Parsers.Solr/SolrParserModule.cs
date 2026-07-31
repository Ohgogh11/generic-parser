using GenericParser.Contracts.Plugins;

namespace GenericParser.Parsers.Solr;

public sealed class SolrParserModule : IParserModule
{
    public ParserDescriptor Descriptor { get; } = new(
        Id: "solr",
        DisplayName: "Solr",
        Version: "1.0.0",
        ContractMajor: 1);
}
