using System.Text.Json.Nodes;

using CohEngine.TestSupport;

namespace CohEngine.Mcp.Tests;

public sealed class ToolErrorPathsTests
{
    private const string Slotted = "shield_scrapper_set_bonuses";

    private static readonly string Server = Path.Join(Path.GetTempPath(), "server-repo");

    // Each position of each argument count a tool takes, with a fully qualified and a relative argument.
    public static TheoryData<int, int, bool> NulArguments()
    {
        return [.. Enumerable.Range(1, 4).SelectMany(count => Enumerable.Range(0, count).SelectMany(position => new[] { (count, position, true), (count, position, false) }))];
    }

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
        string message = $"E40: {Path.Join(client, "x.json")} not found; buildDir '{client}'.";

        Assert.Equal(message, ToolErrorPaths.Scrub(message, [client, null], Server));
    }

    [Fact]
    public void A_clients_own_path_before_a_full_stop_or_at_the_end_keeps_the_clients_spelling()
    {
        string client = Path.Join(Path.GetTempPath(), "client", "b");
        string message = $"E40: look in {client}. Then fix {client}";

        Assert.Equal(message, ToolErrorPaths.Scrub(message, [client], Server));
    }

    [Fact]
    public void A_relative_client_argument_is_not_resolved_against_the_servers_working_directory()
    {
        string here = Directory.GetCurrentDirectory();
        string sibling = Path.Join(Path.GetDirectoryName(here), "other", "x.json");
        string relative = Path.Join("dumps", "b");
        string message = $"E40: {Path.Join(here, "data", "x.json")} and {sibling} and {Path.GetFullPath(Path.Join(relative, "y.json"))} not found; buildDir '{relative}', midsDir '..'.";

        Assert.Equal($"E40: x.json and x.json and y.json not found; buildDir '{relative}', midsDir '..'.", ToolErrorPaths.Scrub(message, [".", "..", relative], serverRoot: null));
    }

    [Theory]
    [InlineData("\\data\\b")]
    [InlineData("/data/b")]
    public void A_client_argument_from_a_root_without_a_drive_is_kept_as_typed(string client)
    {
        string message = $"E164: buildDir '{client}' does not exist; look in {client}{Path.DirectorySeparatorChar}x for it";

        Assert.Equal(message, ToolErrorPaths.Scrub(message, [client], Server));
    }

    [Theory]
    [MemberData(nameof(NulArguments))]
    public void An_argument_the_system_cannot_resolve_is_kept_as_typed(int count, int position, bool qualified)
    {
        string nul = qualified ? Path.Join(Path.GetTempPath(), "a\0b") : "a\0b";
        string?[] arguments = [.. Enumerable.Range(0, count).Select(index => index == position ? nul : Path.Join(Path.GetTempPath(), "arg" + index.ToString(System.Globalization.CultureInfo.InvariantCulture)))];
        string message = $"E164: midsDir '{nul}' does not exist; give an existing directory";

        Assert.Equal(message, ToolErrorPaths.Scrub(message, arguments, Server));
    }

    [Fact]
    public void A_path_longer_than_the_system_allows_is_kept_as_typed()
    {
        string longPath = Path.Join(Path.GetTempPath(), new string('x', 40_000));
        string message = $"E164: buildDir '{longPath}' does not exist; give an existing directory";

        Assert.Equal(message, ToolErrorPaths.Scrub(message, [longPath], Server));
    }

    [Theory]
    [InlineData("E65: cannot read C:\\x\\a.json, check Resistance/+Defense slots; fix it", "E65: cannot read a.json, check Resistance/+Defense slots; fix it")]
    [InlineData("E65: C:\\x\\a.json and D:\\y\\b.json differ; fix it", "E65: a.json and b.json differ; fix it")]
    [InlineData("E65: read C:\\x\\a.json then fix it", "E65: read a.json then fix it")]
    [InlineData("E65: totals file /srv/x/totals.json not found; point it at /srv/y/dumps/b", "E65: totals file totals.json not found; point it at b")]
    [InlineData("E71: no power in C:\\x\\builds\\b deals damage or buffs damage; point the build at an attacker", "E71: no power in b deals damage or buffs damage; point the build at an attacker")]
    [InlineData("E65: '/srv/John Smith/my dumps/a.json' and \"/srv/x y/b.json\" differ; fix it", "E65: 'a.json' and \"b.json\" differ; fix it")]
    [InlineData("E40: /srv/x/a.json (from /srv/y/b.json): bad. See /srv/z/c.json: also bad.", "E40: a.json (from b.json): bad. See c.json: also bad.")]
    public void Another_path_ends_at_its_delimiter_and_the_rest_of_the_message_is_kept(string message, string expected)
    {
        Assert.Equal(expected, ToolErrorPaths.Scrub(message, ["b"], Server));
    }

    [Fact]
    public void A_derived_default_beside_a_client_path_is_cut_and_the_client_path_kept()
    {
        string build = Path.Join(Path.GetTempPath(), "x", "shared", "builds", "b");
        string derived = Path.Join(Path.GetTempPath(), "x", "shared");
        string message = $"E164: the default shared dump directory {derived}, two levels above {build}, does not exist; pass midsDir <dir> with the shared dumps";

        Assert.Equal($"E164: the default shared dump directory shared, two levels above {build}, does not exist; pass midsDir <dir> with the shared dumps", ToolErrorPaths.Scrub(message, [build], Server));
    }

    [Theory]
    [InlineData("P-SET-001: Dominator /Arsenal Control is not a primary; pick one")]
    [InlineData("E1: /usr is not a dump; give one")]
    [InlineData("E1: slots a:\\b are odd; check them")]
    [InlineData("E1: see https://example.com/a/b; read it")]
    public void A_rooted_word_of_one_segment_is_left_as_it_is(string message)
    {
        Assert.Equal(message, ToolErrorPaths.Scrub(message, ["b"], Server));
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
    public void The_root_of_the_servers_repository_gets_a_name_of_its_own_and_a_bare_root_is_left_as_it_is()
    {
        string root = Path.GetPathRoot(Path.GetTempPath())!;

        Assert.Equal($"E1: the server's repository and {root}.", ToolErrorPaths.Scrub($"E1: {Server} and {root}.", ["b"], Server));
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

    [Theory]
    [InlineData("totals", "buildDir", "directory")]
    [InlineData("totals", "mathsPath", "file")]
    [InlineData("chain", "buildDir", "directory")]
    [InlineData("chain", "midsDir", "directory")]
    [InlineData("chain", "midsDb", "directory")]
    [InlineData("check_legality", "buildDir", "directory")]
    [InlineData("check_legality", "midsDir", "directory")]
    public async Task A_path_argument_holding_a_nul_is_an_e164_tool_error_with_its_fix(string tool, string argument, string kind)
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);
        string nul = Path.Join(McpHarness.Store.Root, "a\0b");
        (string Name, object Value)[] arguments = string.Equals(argument, "buildDir", StringComparison.Ordinal) ? [(argument, nul)] : [("buildDir", McpHarness.BuildDir(Slotted)), (argument, nul)];

        string error = await harness.CallErrorAsync(tool, arguments).ConfigureAwait(true);

        Assert.Equal($"E164: {argument} '{nul}' does not exist; give an existing {kind}", error);
    }

    [Fact]
    public async Task A_build_path_longer_than_the_system_allows_is_an_e164_tool_error_with_its_fix()
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);
        string longPath = Path.Join(McpHarness.Store.Root, new string('x', 40_000));

        string error = await harness.CallErrorAsync("totals", ("buildDir", longPath)).ConfigureAwait(true);

        Assert.Equal($"E164: buildDir '{longPath}' does not exist; give an existing directory", error);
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
