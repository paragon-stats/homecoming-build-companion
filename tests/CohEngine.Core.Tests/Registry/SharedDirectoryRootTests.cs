using CohEngine.Core.Diagnostics;
using CohEngine.Core.Registry;

namespace CohEngine.Core.Tests.Registry;

/// <summary>
/// A shared dump directory at a filesystem root is refused once, in <see cref="BuildPaths.MidsDirectory"/>, naming the
/// shared directory's own argument; <see cref="DumpScoring"/>'s own checks name no argument and keep its direct callers safe.
/// </summary>
public sealed class SharedDirectoryRootTests
{
    private static readonly string Root = Path.GetPathRoot(Path.GetTempPath())!;

    [Fact]
    public void A_given_shared_directory_at_a_root_names_its_argument()
    {
        EngineException refusal = Assert.Throws<EngineException>(() => BuildPaths.MidsDirectory(Root, Path.GetTempPath(), "--mids-dir"));

        Assert.Equal(("--mids-dir", $"E164: --mids-dir '{Root}' is a filesystem root, and the engine reads files beside the shared dump directory; give --mids-dir as the shared dump directory"), (refusal.Argument, refusal.Message));
    }

    [Fact]
    public void A_build_at_or_next_to_a_root_has_no_default_and_names_the_shared_directory_argument()
    {
        string nextToRoot = Path.Join(Root, "build");

        string[] arguments = [.. new[] { Root, nextToRoot }.Select(build => Assert.Throws<EngineException>(() => BuildPaths.MidsDirectory(given: null, build, "midsDir")).Argument!)];

        Assert.Equal(["midsDir", "midsDir"], arguments);
    }

    [Fact]
    public void Dump_scoring_called_directly_still_refuses_a_root_without_naming_an_argument()
    {
        EngineException derived = Assert.Throws<EngineException>(() => DumpScoring.DefaultMidsDirectory(Root));
        EngineException beside = Assert.Throws<EngineException>(() => DumpScoring.MathsPath(Root, given: null));

        Assert.Equal((ErrorCodes.E164, ErrorCodes.E164, null, null), (InputErrors.Code(derived), InputErrors.Code(beside), derived.Argument, beside.Argument));
    }
}
