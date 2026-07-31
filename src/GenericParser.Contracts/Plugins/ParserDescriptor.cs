namespace GenericParser.Contracts.Plugins;

public sealed record ParserDescriptor(
    string Id,
    string DisplayName,
    string Version,
    int ContractMajor);
