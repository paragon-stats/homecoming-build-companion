using CohEngine.Core.Registry;

namespace CohEngine.Core.Tests.Registry;

public sealed class SharedFileSetTests
{
    [Fact]
    public void The_assembly_holds_the_shared_files_and_the_maths_tables_as_committed()
    {
        string[] fixtures = [.. BuildPaths.MbdSharedFiles.Select(file => Path.Join(Fixtures.Store.MidsDirectory, file)), Path.Join(Fixtures.Store.Root, "Maths.mhd")];

        Assert.Equal(fixtures.Select(Path.GetFileName).Order(StringComparer.Ordinal), typeof(SharedFileSet).Assembly.GetManifestResourceNames().Order(StringComparer.Ordinal));
        Assert.All(fixtures, path => Assert.Equal(File.ReadAllBytes(path), Bytes(Path.GetFileName(path))));
    }

    private static byte[] Bytes(string resource)
    {
        using Stream stream = typeof(SharedFileSet).Assembly.GetManifestResourceStream(resource)!;
        using MemoryStream bytes = new();
        stream.CopyTo(bytes);
        return bytes.ToArray();
    }
}
