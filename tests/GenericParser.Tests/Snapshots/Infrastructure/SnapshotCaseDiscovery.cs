namespace GenericParser.Tests.Snapshots.Infrastructure;

internal static class SnapshotCaseDiscovery
{
    private const string CasesRelativePath = "tests/GenericParser.Tests/Snapshots/Cases";

    public static IEnumerable<object[]> Discover()
    {
        var casesRoot = GetCasesRoot();

        return Directory
            .EnumerateFiles(casesRoot, "condition.json", SearchOption.AllDirectories)
            .OrderBy(path => path, StringComparer.Ordinal)
            .Select(conditionPath =>
            {
                var caseDirectory = Path.GetDirectoryName(conditionPath)!;
                var expectedPath = Path.Combine(caseDirectory, "result.json");

                if (!File.Exists(expectedPath))
                {
                    throw new FileNotFoundException(
                        $"Snapshot case '{caseDirectory}' is missing result.json.",
                        expectedPath);
                }

                var relativePath = Path.GetRelativePath(casesRoot, caseDirectory)
                    .Replace(Path.DirectorySeparatorChar, '/');
                return new object[] { relativePath };
            });
    }

    public static string GetCaseDirectory(string relativePath) =>
        Path.Combine(GetCasesRoot(), relativePath.Replace('/', Path.DirectorySeparatorChar));

    public static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "GenericParser.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("Could not locate the repository root.");
    }

    private static string GetCasesRoot() =>
        Path.Combine(FindRepositoryRoot(), CasesRelativePath.Replace('/', Path.DirectorySeparatorChar));
}
