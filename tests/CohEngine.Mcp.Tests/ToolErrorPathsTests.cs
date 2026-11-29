using System.Text.Json.Nodes;

using CohEngine.TestSupport;

namespace CohEngine.Mcp.Tests;

public sealed class ToolErrorPathsTests
{
    private const string Slotted = "shield_scrapper_set_bonuses";

    private static readonly string Server = Path.Join(Path.GetTempPath(), "server-repo");

    [Fact]
    public void A_path_under_the_servers_repository_is_named_inside_it()
    {
        string message = $"E35: no canonical power file under {Path.Join(Server, "data", "canonical", "powers")} for ['A.B.C']; re-extract the canonical data";

        Assert.Equal("E35: no canonical power file under the server's data/canonical/powers for ['A.B.C']; re-extract the canonical data", ToolErrorPaths.Scrub(message, ["b"], Server));
    }

    [Fact]
    public void A_path_elsewhere_is_named_by_its_file_name()
    {
        string derived = Path.Join(Path.GetTempPath(), "elsewhere", "archetypes.json");

        Assert.Equal("E65: archetype table archetypes.json not found; point the argument at a Mids dump directory", ToolErrorPaths.Scrub($"E65: archetype table {derived} not found; point the argument at a Mids dump directory", ["b"], serverRoot: null));
    }

    [Fact]
    public void A_clients_own_path_and_a_path_under_it_keep_the_clients_spelling()
    {
        string client = Path.Join(Path.GetTempPath(), "client", "b");
        string relative = Path.Join("dumps", "b");
        string message = $"E40: {Path.Join(client, "x.json")} not found, nor {Path.GetFullPath(Path.Join(relative, "y.json"))}; buildDir '{client}'.";

        Assert.Equal($"E40: {Path.Join(client, "x.json")} not found, nor {Path.Join(relative, "y.json")}; buildDir '{client}'.", ToolErrorPaths.Scrub(message, [client, null, relative], Server));
    }

    [Theory]
    [InlineData("E72: an input is missing a key or holds the wrong shape (from buildDir 'b'); re-dump the build")]
    [InlineData("P-IO-002: Steadfast Protection: Resistance/+Defense unique not slotted; slot it")]
    [InlineData("E50: 1 / 2 is not a fraction; give and/or take")]
    [InlineData("E72: rule H-FMT/002 and the codes E35/E36 are not paths: E72: still none; see P-SET/004 (and/or E230).")]
    public void Text_with_no_absolute_path_is_left_as_it_is(string message)
    {
        Assert.Equal(message, ToolErrorPaths.Scrub(message, ["b"], Server));
    }

    [Theory]
    [InlineData("s", "sp ace", "John Smith", "srv")]
    [InlineData("John Smith", "repos", "coh engine")]
    public void A_server_root_with_spaces_in_it_is_named_inside_it(params string[] folders)
    {
        string server = Path.Join([Path.GetTempPath(), .. folders]);
        string message = $"E35: no canonical power file under {Path.Join(server, "data", "canonical", "powers")} for ['A.B.C']; re-extract the canonical data";

        Assert.Equal("E35: no canonical power file under the server's data/canonical/powers for ['A.B.C']; re-extract the canonical data", ToolErrorPaths.Scrub(message, ["b"], server));
    }

    [Fact]
    public void A_server_root_under_program_files_is_named_inside_it()
    {
        string server = Path.Join(Path.GetPathRoot(Path.GetTempPath()), "Program Files", "Coh Engine");

        Assert.Equal("E40: the server's strategy/breakpoints.json is missing.", ToolErrorPaths.Scrub($"E40: {Path.Join(server, "strategy", "breakpoints.json")} is missing.", ["b"], server));
    }

    [Fact]
    public void A_client_path_with_a_space_keeps_the_clients_spelling()
    {
        string mids = Path.Join(Path.GetTempPath(), "s", "nope here");
        string build = Path.Join(Path.GetTempPath(), "s", "sp ace", "b ok");
        string missing = $"E164: midsDir '{mids}' does not exist; give an existing directory";
        string totals = $"E65: totals file {Path.Join(build, "totals.json")} not found; point the argument at a Mids dump directory";

        Assert.Equal((missing, totals), (ToolErrorPaths.Scrub(missing, [build, mids], Server), ToolErrorPaths.Scrub(totals, [build, mids], Server)));
    }

    [Fact]
    public void A_client_path_in_forward_slashes_or_with_a_trailing_separator_keeps_the_clients_spelling()
    {
        string build = Path.Join(Path.GetTempPath(), "c l", "b");
        string forward = build.Replace('\\', '/');
        string trailing = build + Path.DirectorySeparatorChar;
        string message = $"E65: totals file {Path.Join(build, "totals.json")} not found; fix it";

        Assert.Equal(
            ($"E65: totals file {forward}{Path.DirectorySeparatorChar}totals.json not found; fix it", message),
            (ToolErrorPaths.Scrub(message, [forward], Server), ToolErrorPaths.Scrub(message, [trailing], Server)));
    }

    [Fact]
    public void A_client_path_in_another_letter_case_keeps_the_clients_spelling_on_windows()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows paths are blind to letter case.");
        string build = Path.Join(Path.GetTempPath(), "Case Dir", "B");

        Assert.Equal($"E65: totals file {Path.Join(build, "totals.json")} not found; fix it", ToolErrorPaths.Scrub($"E65: totals file {Path.Join(build.ToLowerInvariant(), "totals.json")} not found; fix it", [build], Server));
    }

    [Fact]
    public void A_message_with_a_client_path_and_a_server_path_keeps_one_and_describes_the_other()
    {
        string server = Path.Join(Path.GetTempPath(), "my server");
        string build = Path.Join(Path.GetTempPath(), "my builds", "b 1");
        string message = $"E35: no power under {Path.Join(server, "data", "canonical", "powers")}: buildDir '{build}' names one; re-dump";

        Assert.Equal($"E35: no power under the server's data/canonical/powers: buildDir '{build}' names one; re-dump", ToolErrorPaths.Scrub(message, [build], server));
    }

    [Fact]
    public void Another_path_with_spaces_is_removed_up_to_the_end_of_its_clause()
    {
        string other = Path.Join(Path.GetTempPath(), "some where", "John Smith", "archetypes.json");

        Assert.Equal("E65: archetype table archetypes.json not found; point it (archetypes.json).", ToolErrorPaths.Scrub($"E65: archetype table {other} not found; point it ({other}).", ["b"], Server));
    }

    [Fact]
    public void The_root_of_the_servers_repository_and_a_bare_root_get_names_of_their_own()
    {
        string root = Path.GetPathRoot(Path.GetTempPath())!;

        Assert.Equal("E1: the server's repository and a server path.", ToolErrorPaths.Scrub($"E1: {Server} and {root}.", ["b"], Server));
    }

    [Fact]
    public async Task An_unported_feature_in_a_real_dump_is_a_tool_error_with_its_own_code()
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);
        using TempTree tree = new();
        string buildDir = UnportedDumps.IncarnateGrantPower(tree, McpHarness.Store.MidsDirectory);

        string error = await harness.CallErrorAsync("totals", ("buildDir", buildDir), ("midsDir", McpHarness.Store.MidsDirectory)).ConfigureAwait(true);

        Assert.Equal((true, false), (error.StartsWith("E20: incarnate sub-power '", StringComparison.Ordinal), error.Contains('\n', StringComparison.Ordinal)));
    }

    [Fact]
    public async Task A_chain_tool_error_names_the_default_shared_dump_file_without_the_servers_path()
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);
        using TempTree tree = new();
        string buildDir = tree.CopyFiles(McpHarness.BuildDir(Slotted), Path.Join("shared", "builds", "b"));

        string error = await harness.CallErrorAsync("chain", ("buildDir", buildDir), ("options", new JsonObject { ["stance"] = "melee" })).ConfigureAwait(true);

        Assert.Equal("E65: archetype table archetypes.json not found; point the argument at a Mids dump directory", error);
    }
}
