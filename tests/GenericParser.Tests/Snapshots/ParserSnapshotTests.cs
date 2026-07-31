using System.Text.Json.Nodes;
using GenericParser.Tests.Snapshots.Infrastructure;

namespace GenericParser.Tests.Snapshots;

public sealed class ParserSnapshotTests
{
    public static IEnumerable<object[]> Cases() => SnapshotCaseDiscovery.Discover();

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task Parse_MatchesResultSnapshot(string relativeCasePath)
    {
        var caseDirectory = SnapshotCaseDiscovery.GetCaseDirectory(relativeCasePath);
        var conditionPath = Path.Combine(caseDirectory, "condition.json");
        var resultPath = Path.Combine(caseDirectory, "result.json");

        using var host = new SnapshotTestHost();
        var response = await host.ExecuteAsync(conditionPath, CancellationToken.None);
        var actual = SnapshotJson.Normalize(response);

        if (Environment.GetEnvironmentVariable("UPDATE_SNAPSHOTS") == "1")
        {
            SnapshotJson.Write(resultPath, actual);
            return;
        }

        var expected = SnapshotJson.Read(resultPath);
        Assert.True(
            JsonNode.DeepEquals(expected, actual),
            $"Snapshot '{relativeCasePath}' did not match.{Environment.NewLine}" +
            $"Expected:{Environment.NewLine}{SnapshotJson.Format(expected)}" +
            $"Actual:{Environment.NewLine}{SnapshotJson.Format(actual)}");
    }
}
