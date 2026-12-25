using System.Text.Json.Nodes;

using CohEngine.Core;

using ModelContextProtocol.Client;

namespace CohEngine.Mcp.Tests;

public sealed class HandshakeTests
{
    [Fact]
    public async Task Initialize_reports_the_server_and_its_tools_capability()
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);

        Assert.Equal("coh-engine", harness.Client.ServerInfo?.Name);
        Assert.Equal(EngineInfo.Version, harness.Client.ServerInfo?.Version);
        Assert.NotNull(harness.Client.ServerCapabilities.Tools);
    }

    [Fact]
    public async Task The_mcp_command_takes_only_the_log_detail_switch()
    {
        using StringWriter error = new();

        int code = await McpCommand.RunAsync(["--port", "1"], input: null, output: null, error, TestContext.Current.CancellationToken).ConfigureAwait(true);

        Assert.Equal(2, code);
        Assert.Equal("usage: coh-engine mcp [--log-detail]" + "\n" + "coh-engine mcp: error: E230: unrecognized arguments: --port 1; remove it, or use one of --log-detail" + "\n", error.ToString());
    }

    [Fact]
    public async Task The_mcp_command_ends_its_usage_error_and_its_log_lines_with_lf_whatever_the_writer_uses()
    {
        using StringWriter usage = new() { NewLine = "\r\n" };
        using StringWriter log = new() { NewLine = "\r\n" };

        await McpCommand.RunAsync(["--port", "1"], input: null, output: null, usage, TestContext.Current.CancellationToken).ConfigureAwait(true);
        await using (McpHarness harness = await McpHarness.StartAsync(log).ConfigureAwait(true))
        {
            await harness.CallErrorAsync("totals", ("buildDir", "no-such-build")).ConfigureAwait(true);
        }

        string refused = usage.ToString();
        string logged = log.ToString();
        Assert.Equal((false, "coh-engine mcp: tool totals failed with E164 (EngineException)\n"), (refused.Contains('\r', StringComparison.Ordinal), logged));
    }

    [Theory]
    [InlineData("--help")]
    [InlineData("-h")]
    public async Task Help_prints_the_usage_and_exits_0(string flag)
    {
        using MemoryStream output = new();
        using StringWriter error = new();

        int code = await McpCommand.RunAsync([flag], input: null, output, error, TestContext.Current.CancellationToken).ConfigureAwait(true);

        Assert.Equal((0, "usage: coh-engine mcp [--log-detail]\n", string.Empty), (code, System.Text.Encoding.UTF8.GetString(output.ToArray()), error.ToString()));
    }

    [Fact]
    public async Task Help_with_no_output_stream_goes_to_standard_output()
    {
        using StringWriter error = new();

        int code = await McpCommand.RunAsync(["--help"], input: null, output: null, error, TestContext.Current.CancellationToken).ConfigureAwait(true);

        Assert.Equal((0, string.Empty), (code, error.ToString()));
    }

    [Fact]
    public async Task The_handshake_lists_the_chain_tool_and_calls_it_and_an_unknown_lookup()
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);
        IList<McpClientTool> tools = await harness.Client.ListToolsAsync(cancellationToken: TestContext.Current.CancellationToken).ConfigureAwait(true);
        string buildDir = McpHarness.BuildDir("shield_scrapper_set_bonuses");

        JsonNode plan = await harness.CallJsonAsync("chain", ("buildDir", buildDir), ("options", new JsonObject { ["stance"] = "melee" })).ConfigureAwait(true);
        JsonNode unknown = await harness.CallJsonAsync("power_lookup", ("fullName", "No.Such.Power"), ("buildDir", buildDir)).ConfigureAwait(true);

        string[] arguments = [.. tools.Single(tool => string.Equals(tool.Name, "chain", StringComparison.Ordinal)).JsonSchema.GetProperty("properties").EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal)];
        Assert.Equal(["buildDir", "midsDb", "midsDir", "options"], arguments, StringComparer.Ordinal);
        Assert.Equal("melee", plan["stances"]![0]!["stance"]!.GetValue<string>());
        Assert.StartsWith("E167", unknown["unknown"]!.GetValue<string>(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Tools_list_names_every_tool()
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);

        IList<McpClientTool> tools = await harness.Client.ListToolsAsync(cancellationToken: TestContext.Current.CancellationToken).ConfigureAwait(true);

        string[] expected = ["chain", "check_hard_limits", "check_legality", "check_slotting", "power_lookup", "rules", "score", "set_bonus_lookup", "totals"];
        Assert.Equal(expected, tools.Select(tool => tool.Name).Order(StringComparer.Ordinal), StringComparer.Ordinal);
    }
}
