using CohEngine.Core.Chain;
using CohEngine.TestSupport;

namespace CohEngine.Core.Tests.Chain;

/// <summary>
/// <see cref="ChainRun.ReadFiles"/> against what the planner opens, on copies of real builds with and without a
/// clicks-off dump and the AttribMod table: every listed file in the copies is needed, and every other file in them can
/// go. The canonical data stays the repository's, because its <c>manifest.json</c> stands for the canonical files.
/// </summary>
public sealed class ChainReadFilesTests
{
    private static readonly string Canonical = Path.Join(Fixtures.Store.RepositoryRoot, "data", "canonical");

    // A build that summons pets needs the AttribMod table, so the runs without it take a build with none.
    public static TheoryData<string, bool, bool> Inputs => new()
    {
        { "shield_scrapper_set_bonuses", false, false },
        { "shield_scrapper_set_bonuses", true, false },
        { "characters__account2__hollowmind__main", false, true },
        { "characters__account2__hollowmind__main", true, true },
    };

    [Theory]
    [MemberData(nameof(Inputs))]
    public void Each_listed_file_is_one_the_plan_needs(string build, bool clicksOff, bool midsDb)
    {
        using TempTree whole = new();
        ChainRequest request = Copy(whole, build, clicksOff, midsDb);
        string planned = Planned(request);
        IReadOnlyList<string> listed = ChainRun.Plan(request, "all", form: null, "b").ReadFiles(request);
        int index = 0;
        foreach (string file in listed.Where(file => file.StartsWith(whole.Root, StringComparison.Ordinal)))
        {
            using TempTree tree = new();
            ChainRequest copy = Copy(tree, build, clicksOff, midsDb);
            File.Delete(Path.Join(tree.Root, Path.GetRelativePath(whole.Root, file)));

            string? without = null;
            Exception? failure = Record.Exception(() => without = Planned(copy));

            Assert.True(failure is not null || !string.Equals(planned, without, StringComparison.Ordinal), $"the plan does not need {Path.GetRelativePath(whole.Root, file)}");
            index++;
        }

        Assert.Equal((listed.Count - 1, Path.Join(Canonical, "manifest.json")), (index, listed[^1]));
    }

    [Theory]
    [MemberData(nameof(Inputs))]
    public void No_file_outside_the_list_changes_the_plan(string build, bool clicksOff, bool midsDb)
    {
        using TempTree whole = new();
        string planned = Planned(Copy(whole, build, clicksOff, midsDb));
        using TempTree tree = new();
        ChainRequest request = Copy(tree, build, clicksOff, midsDb);
        HashSet<string> listed = new(ChainRun.Plan(request, "all", form: null, "b").ReadFiles(request), StringComparer.Ordinal);

        foreach (string file in Directory.GetFiles(tree.Root, "*", SearchOption.AllDirectories).Where(file => !listed.Contains(file)))
        {
            File.Delete(file);
        }

        Assert.Equal(planned, Planned(request));
    }

    /// <summary>Copies the planner's inputs below the tree: the strategy files, the shared dumps, the build, its clicks-off dump and the AttribMod table.</summary>
    private static ChainRequest Copy(TempTree tree, string build, bool clicksOff, bool midsDb)
    {
        tree.CopyFiles(Path.Join(Fixtures.Store.RepositoryRoot, "strategy"), "strategy");
        string mids = tree.CopyFiles(Fixtures.Store.MidsDirectory, "mids");
        string source = Path.Join(Fixtures.Store.MidsDirectory, "builds", build);
        string copied = tree.CopyFiles(source, "mids/builds/b");
        if (clicksOff)
        {
            tree.CopyFiles(source, "mids/builds/b_clicksoff");
        }

        return new ChainRequest
        {
            BuildDir = copied,
            MidsDir = mids,
            MidsDb = midsDb ? tree.CopyFiles(Path.Join(Fixtures.Store.Root, "attribmod"), "db") : null,
            Canonical = Canonical,
            RepoRoot = tree.Root,
        };
    }

    private static string Planned(ChainRequest request)
    {
        return ChainRun.Plan(request, "all", form: null, "b").Json();
    }
}
