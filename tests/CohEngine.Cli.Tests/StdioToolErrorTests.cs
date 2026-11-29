using System.Text.Json.Nodes;

using CohEngine.TestSupport;

namespace CohEngine.Cli.Tests;

/// <summary>
/// Runs every tool's failures over the real stdio server, placed with its data and working directory under a folder whose
/// name holds a unique marker, spaces, a comma and a quote, and proves no tool error carries a path the client did not send.
/// </summary>
public sealed class StdioToolErrorTests
{
    private const string Bane = "reference/arachnos-soldier/bane-mace/bane-leviathan.mbd";

    private static readonly FixtureStore Store = FixtureStore.Locate(AppContext.BaseDirectory);

    [Fact]
    public async Task No_tool_error_over_stdio_carries_the_servers_paths_and_stdout_holds_only_protocol_messages()
    {
        using TempTree tree = new();
        string marker = "coh marker " + Guid.NewGuid().ToString("N") + ", 'q'";
        string root = tree.FullPath(marker);
        string server = ServerUnder(Path.Join(root, "repo"));
        string work = Path.Join(root, "work");
        tree.CopyFiles(Path.Join(Store.MidsDirectory, "builds", "shield_scrapper_set_bonuses"), Path.Join(marker, "work", "b"));
        Directory.CreateDirectory(Path.Join(work, "empty"));
        File.Copy(BuildFileFixtures.Sample(Bane), Path.Join(work, "bane.mbd"));
        string incarnate = UnportedDumps.IncarnateGrantPower(tree, Store.MidsDirectory);
        (string Tool, JsonObject Arguments)[] calls = Calls(work, incarnate);

        (List<string> lines, string error) = await StdioServer.RunAsync(Path.Join(server, "CohEngine.Cli.exe"), work, calls).ConfigureAwait(true);

        JsonNode[] messages = [.. lines.Select(line => JsonNode.Parse(line)!)];
        Assert.All(messages, message => Assert.Equal("2.0", message["jsonrpc"]!.GetValue<string>()));
        Assert.Equal(string.Empty, error);
        string profile = Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
        for (int index = 0; index < calls.Length; index++)
        {
            JsonNode result = messages.Single(message => message["id"]?.GetValue<int>() == index + 1)["result"]!;
            string text = result["content"]![0]!["text"]!.GetValue<string>();
            string stripped = calls[index].Arguments.Select(pair => pair.Value?.ToString() ?? string.Empty).Where(value => value.Length > 1).Aggregate(text, (rest, value) => rest.Replace(value, string.Empty, StringComparison.Ordinal));
            Assert.True(result["isError"]!.GetValue<bool>(), text);
            Assert.DoesNotContain("An error occurred invoking", text, StringComparison.Ordinal);
            Assert.DoesNotContain(marker, stripped, StringComparison.Ordinal);
            Assert.DoesNotContain(profile, stripped, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(stripped, character => character is '\\' or '\n');
            Assert.DoesNotContain(":/", stripped, StringComparison.Ordinal);
        }
    }

    // Every tool that can fail, with relative and absolute arguments; the server finds its repository above its own folder.
    private static (string Tool, JsonObject Arguments)[] Calls(string work, string incarnate)
    {
        string missing = Path.Join(work, "no-such-build");
        return
        [
            ("check_legality", new JsonObject { ["buildDir"] = "no-such-build" }),
            ("check_hard_limits", new JsonObject { ["buildDir"] = missing }),
            ("check_slotting", new JsonObject { ["buildDir"] = "bane.mbd" }),
            ("check_hard_limits", new JsonObject { ["buildDir"] = "empty" }),
            ("check_legality", new JsonObject { ["buildDir"] = Path.Join(work, "empty") }),
            ("score", new JsonObject { ["buildDir"] = "b", ["midsDir"] = Store.MidsDirectory, ["attribModPath"] = "." }),
            ("score", new JsonObject { ["buildDir"] = "empty", ["midsDir"] = Store.MidsDirectory }),
            ("totals", new JsonObject { ["buildDir"] = "a\0b" }),
            ("totals", new JsonObject { ["buildDir"] = incarnate, ["midsDir"] = Store.MidsDirectory }),
            ("set_bonus_lookup", new JsonObject { ["setName"] = "x", ["buildDir"] = "b", ["bogus"] = 1 }),
            ("set_bonus_lookup", new JsonObject { ["setName"] = "x", ["buildDir"] = missing }),
            ("power_lookup", new JsonObject { ["buildDir"] = "b" }),
            ("power_lookup", new JsonObject { ["fullName"] = "A.B.C", ["buildDir"] = "empty" }),
            ("chain", new JsonObject { ["buildDir"] = Path.Join(work, "bane.mbd") }),
            ("chain", new JsonObject { ["buildDir"] = "b" }),
            ("chain", new JsonObject { ["buildDir"] = "b", ["midsDir"] = Store.MidsDirectory }),
            ("chain", new JsonObject { ["buildDir"] = 42 }),
            ("chain", new JsonObject { ["buildDir"] = "b", ["midsDb"] = "no-such-folder" }),
            ("chain", new JsonObject { ["buildDir"] = "b", ["midsDir"] = Store.MidsDirectory, ["options"] = new JsonObject { ["stance"] = "side" } }),
        ];
    }

    // A copy of the server and the one repository file the planner needs, with an empty canonical powers folder.
    private static string ServerUnder(string repository)
    {
        string server = Path.Join(repository, "server");
        Directory.CreateDirectory(server);
        Directory.CreateDirectory(Path.Join(repository, "data", "canonical", "powers"));
        Directory.CreateDirectory(Path.Join(repository, "strategy"));
        File.Copy(Path.Join(Store.RepositoryRoot, "strategy", "breakpoints.json"), Path.Join(repository, "strategy", "breakpoints.json"));
        foreach (string file in Directory.GetFiles(AppContext.BaseDirectory).Where(file => !Path.GetFileName(file).Contains(".Tests.", StringComparison.Ordinal)))
        {
            File.Copy(file, Path.Join(server, Path.GetFileName(file)));
        }

        return server;
    }
}
