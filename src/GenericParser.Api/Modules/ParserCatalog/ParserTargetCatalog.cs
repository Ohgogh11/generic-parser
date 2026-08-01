namespace GenericParser.Api.Modules.ParserCatalog;

public sealed class ParserTargetCatalog
{
    private readonly IReadOnlyDictionary<string, ParserTarget> _targets;

    public ParserTargetCatalog(IEnumerable<ParserTarget> registeredTargets)
    {
        var targets = registeredTargets.ToArray();
        if (targets.Length == 0)
        {
            throw new InvalidOperationException("At least one parser target must be registered.");
        }

        var duplicateId = targets
            .GroupBy(target => target.Descriptor.Id, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(group => group.Count() > 1);
        if (duplicateId is not null)
        {
            throw new InvalidOperationException(
                $"More than one parser target uses id '{duplicateId.Key}'.");
        }

        _targets = targets.ToDictionary(
            target => target.Descriptor.Id,
            StringComparer.OrdinalIgnoreCase);
        ParserIds = _targets.Keys
            .OrderBy(id => id, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public IReadOnlyList<string> ParserIds { get; }

    internal IReadOnlyList<ParserTarget> Select(IReadOnlyList<string>? requestedIds)
    {
        if (requestedIds is null || requestedIds.Count == 0)
        {
            return ParserIds.Select(id => _targets[id]).ToArray();
        }

        var requested = requestedIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var unknown = requested.Except(ParserIds, StringComparer.OrdinalIgnoreCase).ToArray();
        if (unknown.Length > 0)
        {
            throw new UnknownParserException(unknown);
        }

        return ParserIds
            .Where(requested.Contains)
            .Select(id => _targets[id])
            .ToArray();
    }
}
