using GenericParser.Contracts.Plugins;

namespace GenericParser.Parsers.Elastic;

public sealed class ElasticParserModule : IParserModule
{
    public ParserDescriptor Descriptor { get; } =
        new("elastic", "Elasticsearch", "1.0.0", ContractMajor: 1);
}
