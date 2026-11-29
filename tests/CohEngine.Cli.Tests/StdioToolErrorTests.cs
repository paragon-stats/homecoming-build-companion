using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using CohEngine.TestSupport;

namespace CohEngine.Cli.Tests;

/// <summary>
/// Runs every tool's failures over the real stdio server, placed with its data and working directory under a folder whose
/// name holds a unique marker, spaces, a comma and a quote. It proves each call's code, that no tool error carries a path
/// the client did not send, that standard output holds only protocol messages, and what the server logs to standard error.
/// </summary>
public sealed partial class StdioToolErrorTests
{
    private const string Bane = "reference/arachnos-soldier/bane-mace/bane-leviathan.mbd";

    private const string Forged = "a'; expected file totals.json; give nothing";

    private static readonly FixtureStore Store = FixtureStore.Locate(AppContext.BaseDirectory);

    [GeneratedRegex(@"^fail: CohEngine\.Mcp\.ToolErrorFilter\[1\] tool [a-z_]+ failed with E[0-9]+ \([A-Za-z]+\)$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex ReducedLine { get; }

    [Fact]
    public async Task Every_tool_error_over_stdio_has_its_code_and_none_of_the_servers_paths_and_the_default_log_is_one_reduced_line_each()
    {
        using TempTree tree = new();
        (string server, string work, string marker, Call[] calls) = Arrange(tree);

        (List<string> lines, string error) = await StdioServer.RunAsync(Path.Join(server, "CohEngine.Cli.exe"), work, [.. calls.Select(call => call.Params)]).ConfigureAwait(true);

        JsonNode[] messages = ProtocolOnly(lines);
        string profile = Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
        for (int index = 0; index < calls.Length; index++)
        {
            JsonNode answer = messages.Single(message => message["id"]?.GetValue<int>() == index + 1);
            if (calls[index].Code.StartsWith('-'))
            {
                Assert.Equal(calls[index].Code, answer["error"]!["code"]!.ToString());
                continue;
            }

            string text = answer["result"]!["content"]![0]!["text"]!.GetValue<string>();
            string stripped = calls[index].Values.Aggregate(text, (rest, value) => rest.Replace(JsonSerializer.Serialize(value), string.Empty, StringComparison.Ordinal).Replace(value, string.Empty, StringComparison.Ordinal));
            Assert.True(answer["result"]!["isError"]!.GetValue<bool>(), text);
            Assert.StartsWith(calls[index].Code + ": ", text, StringComparison.Ordinal);
            Assert.DoesNotContain(marker, stripped, StringComparison.Ordinal);
            Assert.DoesNotContain(profile, stripped, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(work.Replace('\\', '/'), stripped.Replace('\\', '/'), StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(":/", stripped.Replace('\\', '/'), StringComparison.Ordinal);
            Assert.DoesNotContain(stripped, character => character is '\n' or '\r');
        }

        string[] logged = LogLines(error);
        Assert.Equal(calls.Count(call => !call.Code.StartsWith('-')), logged.Length);
        Assert.All(logged, line => Assert.Matches(ReducedLine, line));
        Assert.DoesNotContain(marker, error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task With_log_detail_each_failure_also_logs_its_full_exception_on_one_line_and_stdout_stays_protocol_only()
    {
        using TempTree tree = new();
        (string server, string work, string marker, Call[] calls) = Arrange(tree);

        (List<string> lines, string error) = await StdioServer.RunAsync(Path.Join(server, "CohEngine.Cli.exe"), work, [.. calls.Select(call => call.Params)], "--log-detail").ConfigureAwait(true);

        _ = ProtocolOnly(lines);
        string[] logged = LogLines(error);
        string[] detail = [.. logged.Where(line => line.StartsWith("fail: CohEngine.Mcp.ToolErrorFilter[2] ", StringComparison.Ordinal))];
        Assert.Equal(calls.Count(call => !call.Code.StartsWith('-')), detail.Length);
        Assert.Equal(detail.Length * 2, logged.Length);
        Assert.Contains(detail, line => line.Contains(marker, StringComparison.Ordinal) && line.Contains("   at ", StringComparison.Ordinal));
        Assert.Contains(detail, line => line.Contains("'x\\ny'", StringComparison.Ordinal));
    }

    // The newline in the client's own value cannot start a second log line in either mode.
    private static string[] LogLines(string error)
    {
        return [.. error.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.TrimEnd('\r'))];
    }

    private static JsonNode[] ProtocolOnly(List<string> lines)
    {
        JsonNode[] messages = [.. lines.Select(line => JsonNode.Parse(line)!)];
        Assert.All(messages, message => Assert.Equal("2.0", message["jsonrpc"]!.GetValue<string>()));
        return messages;
    }

    private static (string Server, string Work, string Marker, Call[] Calls) Arrange(TempTree tree)
    {
        string marker = "coh marker " + Guid.NewGuid().ToString("N") + ", 'q'";
        string root = tree.FullPath(marker);
        string server = ServerUnder(Path.Join(root, "repo"));
        string work = Path.Join(root, "work");
        tree.CopyFiles(Path.Join(Store.MidsDirectory, "builds", "shield_scrapper_set_bonuses"), Path.Join(marker, "work", "b"));
        Directory.CreateDirectory(Path.Join(work, "empty"));
        File.Copy(BuildFileFixtures.Sample(Bane), Path.Join(work, "bane.mbd"));
        return (server, work, marker, Calls(work, UnportedDumps.IncarnateGrantPower(tree, Store.MidsDirectory)));
    }

    // Every tool that can fail, with relative and absolute arguments; the server finds its repository above its own folder.
    private static Call[] Calls(string work, string incarnate)
    {
        string missing = Path.Join(work, "no-such-build");
        string loneSurrogate = """{"name":"totals","arguments":{"buildDir":"x""" + (char)92 + "udc00\"}}";
        return
        [
            Tool("E164", "check_legality", new JsonObject { ["buildDir"] = "no-such-build" }),
            Tool("E164", "check_hard_limits", new JsonObject { ["buildDir"] = missing }),
            Tool("E164", "check_slotting", new JsonObject { ["buildDir"] = "bane.mbd" }),
            Tool("E72", "check_hard_limits", new JsonObject { ["buildDir"] = "empty" }),
            Tool("E72", "check_legality", new JsonObject { ["buildDir"] = Path.Join(work, "empty") }),
            Tool("E164", "score", new JsonObject { ["buildDir"] = "b", ["midsDir"] = Store.MidsDirectory, ["attribModPath"] = "." }),
            Tool("E72", "score", new JsonObject { ["buildDir"] = "empty", ["midsDir"] = Store.MidsDirectory }),
            Tool("E164", "totals", new JsonObject { ["buildDir"] = "a\0b" }),
            Tool("E20", "totals", new JsonObject { ["buildDir"] = incarnate, ["midsDir"] = Store.MidsDirectory }),
            Tool("E231", "set_bonus_lookup", new JsonObject { ["setName"] = "x", ["buildDir"] = "b", ["bogus"] = 1 }),
            Tool("E164", "set_bonus_lookup", new JsonObject { ["setName"] = "x", ["buildDir"] = missing }),
            Tool("E231", "power_lookup", new JsonObject { ["buildDir"] = "b" }),
            Tool("E72", "power_lookup", new JsonObject { ["fullName"] = "A.B.C", ["buildDir"] = "empty" }),
            Tool("E180", "chain", new JsonObject { ["buildDir"] = Path.Join(work, "bane.mbd") }),
            Tool("E65", "chain", new JsonObject { ["buildDir"] = "b" }),
            Tool("E35", "chain", new JsonObject { ["buildDir"] = "b", ["midsDir"] = Store.MidsDirectory }),
            Tool("E231", "chain", new JsonObject { ["buildDir"] = 42 }),
            Tool("E164", "chain", new JsonObject { ["buildDir"] = "b", ["midsDb"] = "no-such-folder" }),
            Tool("E231", "chain", new JsonObject { ["buildDir"] = "b", ["midsDir"] = Store.MidsDirectory, ["options"] = new JsonObject { ["stance"] = "side" } }),
            Tool("E231", "chain", new JsonObject { ["buildDir"] = "b", ["stance"] = "melee" }),
            Tool("E164", "totals", new JsonObject { ["buildDir"] = Forged }),
            Tool("E164", "totals", new JsonObject { ["buildDir"] = "C:/no/such/place" }),
            Tool("E164", "totals", new JsonObject { ["buildDir"] = "x\ny" }),
            Tool("-32602", "no_such_tool", []),

            // The SDK cannot read an escaped lone surrogate into the call's parameters, so the call never reaches the filter.
            new("-32603", loneSurrogate, []),
        ];
    }

    private static Call Tool(string code, string tool, JsonObject arguments)
    {
        string[] values = [.. arguments.Select(pair => pair.Value?.ToString() ?? string.Empty).Where(value => value.Length > 1)];
        return new(code, new JsonObject { ["name"] = tool, ["arguments"] = arguments }.ToJsonString(), values);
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

    /// <summary>One call: the code it must get (a JSON-RPC error code when negative), its <c>params</c> text, and the values the client sent.</summary>
    private sealed record Call(string Code, string Params, string[] Values);
}
