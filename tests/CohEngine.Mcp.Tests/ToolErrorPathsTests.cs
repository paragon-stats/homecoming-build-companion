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
    public void Text_with_no_absolute_path_is_left_as_it_is(string message)
    {
        Assert.Equal(message, ToolErrorPaths.Scrub(message, ["b"], Server));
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
