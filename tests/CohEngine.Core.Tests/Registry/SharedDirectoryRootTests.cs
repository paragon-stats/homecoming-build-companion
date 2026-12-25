using CohEngine.Core.Diagnostics;
using CohEngine.Core.Registry;

namespace CohEngine.Core.Tests.Registry;

/// <summary>
/// A shared dump directory at a filesystem root, such as the root of a mapped drive or a share, is accepted; only the
/// files that sit beside it, <c>AttribMod.json</c> and <c>Maths.mhd</c>, have no default there, and that refusal names
/// <c>midsDir</c>, which every tool takes. A build at or next to the root has no default shared directory.
/// </summary>
public sealed class SharedDirectoryRootTests
{
    private static readonly string Root = Path.GetPathRoot(Path.GetTempPath())!;

    [Fact]
    public void A_given_shared_directory_at_a_root_is_accepted()
    {
        Assert.Equal(Root, BuildPaths.MidsDirectory(Root, Path.Join(Root, "builds", "build"), "midsDir"));
    }

    [Fact]
    public void Beside_a_root_shared_directory_the_file_paths_the_client_gives_are_used()
    {
        Assert.Equal(("attribmod.json", "maths.mhd"), (DumpScoring.AttribModPath(Root, "attribmod.json"), DumpScoring.MathsPath(Root, "maths.mhd")));
    }

    [Fact]
    public void Beside_a_root_shared_directory_a_file_the_client_did_not_give_is_refused_naming_mids_dir()
    {
        string?[] arguments = [Assert.Throws<EngineException>(() => DumpScoring.AttribModPath(Root, given: null)).Argument, Assert.Throws<EngineException>(() => DumpScoring.MathsPath(Root, given: null)).Argument];

        Assert.Equal(["midsDir", "midsDir"], arguments);
    }

    [Fact]
    public void A_build_at_or_next_to_a_root_has_no_default_and_names_the_shared_directory_argument()
    {
        string nextToRoot = Path.Join(Root, "build");

        string[] arguments = [.. new[] { Root, nextToRoot }.Select(build => Assert.Throws<EngineException>(() => BuildPaths.MidsDirectory(given: null, build, "midsDir")).Argument!)];

        Assert.Equal(["midsDir", "midsDir"], arguments);
    }

    [Fact]
    public void A_build_two_levels_below_a_root_defaults_to_the_root()
    {
        string build = Path.Join(Root, Path.GetFileName(Path.TrimEndingDirectorySeparator(Path.GetTempPath())), "build");

        Assert.Equal(Root, BuildPaths.MidsDirectory(given: null, build, "midsDir"));
    }

    [Fact]
    public void Dump_scoring_called_directly_still_refuses_a_build_at_the_root_without_naming_an_argument()
    {
        EngineException derived = Assert.Throws<EngineException>(() => DumpScoring.DefaultMidsDirectory(Root));

        Assert.Equal((ErrorCodes.E164, null), (InputErrors.Code(derived), derived.Argument));
    }
}
