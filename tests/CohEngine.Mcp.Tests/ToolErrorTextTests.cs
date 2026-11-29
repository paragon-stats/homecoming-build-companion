using System.Text.Json;
using System.Text.Json.Nodes;

using CohEngine.Core.Diagnostics;
using CohEngine.TestSupport;

using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace CohEngine.Mcp.Tests;

public sealed class ToolErrorTextTests
{
    private const string Slotted = "shield_scrapper_set_bonuses";

    private const string Bane = "reference/arachnos-soldier/bane-mace/bane-leviathan.mbd";

    private const string E164 = "E164: a path the tool needs was not given, does not exist, or is a directory where a file is needed";

    private const string E164Fix = "give an existing directory for buildDir, midsDir and midsDb and an existing file for a .mbd buildDir, attribModPath and mathsPath, give midsDir with a .mbd buildDir or a buildDir at or next to the filesystem root, and give attribModPath and mathsPath when midsDir is a filesystem root";

    private const string E231 = "E231: an argument is missing, is not one the tool takes, or is not of the type or value the tool's input schema gives";

    private const string E231Fix = "send every argument the tool's input schema requires and no other, each of the type and value it gives, to a tool that is on offer";

    private const string E72Fix = "give buildDir as a complete Mids dump directory and midsDir, by default two levels above buildDir, as the directory holding the shared dumps, and re-dump the build if a file is damaged";

    [Fact]
    public async Task A_missing_build_directory_names_the_argument_and_the_value_as_sent()
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);

        string error = await harness.CallErrorAsync("check_legality", ("buildDir", "no-such-build")).ConfigureAwait(true);

        Assert.Equal($"{E164}; argument buildDir 'no-such-build'; {E164Fix}", error);
    }

    [Fact]
    public async Task A_mbd_given_to_chain_is_e180_with_its_fixed_fix()
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);
        string mbd = BuildFileFixtures.Sample(Bane);

        string error = await harness.CallErrorAsync("chain", ("buildDir", mbd)).ConfigureAwait(true);

        Assert.Equal($"E180: the tool computes from a Mids dump and was given a .mbd file, which holds no power effects; argument buildDir '{mbd}'; give the build's Mids dump directory as buildDir, or call check_legality, check_hard_limits or check_slotting, which take a .mbd", error);
    }

    [Fact]
    public async Task A_missing_dump_file_names_the_fixed_file_and_no_path()
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);
        using TempTree tree = new();
        Directory.CreateDirectory(tree.FullPath("empty"));

        string error = await harness.CallErrorAsync("check_hard_limits", ("buildDir", tree.FullPath("empty"))).ConfigureAwait(true);

        Assert.Equal($"E72: an input file cannot be read, or is not JSON of the shape the engine reads; expected file powers_effects.json; {E72Fix}", error);
    }

    [Fact]
    public async Task The_default_shared_directory_without_archetypes_is_e65_naming_the_file()
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);
        using TempTree tree = new();
        string buildDir = tree.CopyFiles(McpHarness.BuildDir(Slotted), Path.Join("shared", "builds", "b"));

        string error = await harness.CallErrorAsync("chain", ("buildDir", buildDir), ("options", new JsonObject { ["stance"] = "melee" })).ConfigureAwait(true);

        Assert.Equal("E65: a file the attack-chain planner reads is missing, or the form asked for is not one of the build's; expected file archetypes.json; give buildDir as a Mids dump directory holding totals.json and midsDir, by default two levels above buildDir, as the shared dump directory holding archetypes.json, and send options.form as one of the build's forms or leave it out", error);
    }

    [Fact]
    public async Task A_zero_standoff_is_e70_naming_the_option_and_its_value()
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);

        string error = await harness.CallErrorAsync("chain", ("buildDir", McpHarness.BuildDir(Slotted)), ("options", new JsonObject { ["standoff"] = 0 })).ConfigureAwait(true);

        Assert.Equal("E70: the ranged standoff is not a positive number of feet; argument options.standoff '0'; send options.standoff as a number of feet above 0, or leave it out", error);
    }

    [Fact]
    public async Task An_unported_incarnate_path_in_a_real_dump_is_e20()
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);
        using TempTree tree = new();
        string buildDir = UnportedDumps.IncarnateGrantPower(tree, McpHarness.Store.MidsDirectory);

        string error = await harness.CallErrorAsync("totals", ("buildDir", buildDir), ("midsDir", McpHarness.Store.MidsDirectory)).ConfigureAwait(true);

        Assert.Equal("E20: the build slots an incarnate power whose effect the engine does not compute yet; no tool can compute this build's totals or scores yet, so use a build without that incarnate power", error);
    }

    [Theory]
    [InlineData("missing", "check_legality", """{}""", "buildDir", ErrorCodeTable.Required)]
    [InlineData("wrong type", "chain", """{"buildDir":42}""", "buildDir '42'", "a JSON string")]
    [InlineData("unknown", "chain", """{"buildDir":"b","stance":"melee"}""", "stance 'melee'", ErrorCodeTable.NoSuchArgument)]
    [InlineData("options not an object", "chain", """{"buildDir":"b","options":"ranged"}""", "options 'ranged'", "a JSON object or null")]
    [InlineData("member of the wrong type", "chain", """{"buildDir":"b","options":{"standoff":"30"}}""", "options.standoff '30'", "a JSON number or null")]
    [InlineData("number too large", "chain", """{"buildDir":"b","options":{"standoff":1e400}}""", "options.standoff '1e400'", "a JSON number or null")]
    [InlineData("unknown member", "chain", """{"buildDir":"b","options":{"Stance":"melee"}}""", "options.Stance 'melee'", ErrorCodeTable.NoSuchArgument)]
    [InlineData("choice", "chain", """{"buildDir":"B","options":{"stance":"side"}}""", "options.stance 'side'", "one of melee, ranged, hybrid, all")]
    public async Task An_argument_the_schema_refuses_is_e231_naming_it_and_what_was_expected(string kind, string tool, string arguments, string named, string expected)
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);
        Dictionary<string, JsonElement> sent = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(arguments.Replace("\"B\"", JsonSerializer.Serialize(McpHarness.BuildDir(Slotted)), StringComparison.Ordinal))!;

        CallToolResult result = await harness.Client.CallToolAsync(new CallToolRequestParams { Name = tool, Arguments = sent }, TestContext.Current.CancellationToken).ConfigureAwait(true);

        Assert.True(result.IsError, kind);
        Assert.Equal($"{E231}; argument {named}; expected {expected}; {E231Fix}", Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text);
    }

    [Fact]
    public async Task An_unknown_tool_stays_a_protocol_error()
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);

        await Assert.ThrowsAsync<McpProtocolException>(async () => await harness.CallAsync("no_such_tool").ConfigureAwait(true)).ConfigureAwait(true);
    }

    [Theory]
    [InlineData("a\0b", "a\uFFFDb")]
    [InlineData("a\nb\r\u2028c\u202Ed", "a\uFFFDb\uFFFD\uFFFDc\uFFFDd")]
    public async Task A_control_character_in_an_argument_is_replaced_so_the_error_stays_one_line(string value, string shown)
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);

        string error = await harness.CallErrorAsync("totals", ("buildDir", value)).ConfigureAwait(true);

        Assert.Equal($"{E164}; argument buildDir '{shown}'; {E164Fix}", error);
    }

    [Fact]
    public async Task A_40000_character_argument_is_cut_to_200_characters_with_a_fixed_note()
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);

        string error = await harness.CallErrorAsync("totals", ("buildDir", new string('x', 40_000))).ConfigureAwait(true);

        Assert.Equal($"{E164}; argument buildDir '{new string('x', 200)}' (cut to 200 of 40000 characters); {E164Fix}", error);
    }

    [Fact]
    public void A_cut_never_splits_a_surrogate_pair()
    {
        string value = new string('x', 199) + "\U0001F600" + "y";

        string error = ToolErrorText.Compose(ErrorCodes.E164, new ToolArgument("buildDir", value), expected: null);

        Assert.Contains($"'{new string('x', 199)}' (cut to 199 of 202 characters)", error, StringComparison.Ordinal);
    }

    [Fact]
    public void A_code_the_table_does_not_hold_and_an_expected_text_outside_the_fixed_sets_are_not_echoed()
    {
        string error = ToolErrorText.Compose("E999", argument: null, expected: "C:\\Users\\someone\\totals.json");

        Assert.Equal(McpHarness.Error(ErrorCodes.E232), error);
    }

    [Fact]
    public void An_internal_failure_is_e232_with_none_of_its_message()
    {
        CallToolResult result = ToolErrorFilter.Refusal(new InvalidOperationException("secret C:\\Users\\someone\\x"), arguments: null);

        Assert.Equal((true, "E232: the server failed while running the tool, for a reason it does not send to clients; call the tool again, and if it fails the same way, ask the server's operator to run the matching coh-engine command, which prints the cause"), (result.IsError, Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text));
    }

    [Fact]
    public void A_call_with_no_arguments_names_the_argument_without_a_value()
    {
        CallToolResult result = ToolErrorFilter.Refusal(new EngineException("E164: buildDir 'C:\\x' does not exist") { Argument = "buildDir" }, arguments: null);

        Assert.Equal(McpHarness.Error(ErrorCodes.E164, "buildDir"), Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text);
    }

    [Fact]
    public void Only_a_protocol_error_and_a_cancellation_the_client_asked_for_keep_the_sdks_handling()
    {
        using CancellationTokenSource cancelled = new();
        cancelled.Cancel();

        bool[] mapped =
        [
            ToolErrorFilter.IsToolFailure(new McpProtocolException("bad"), CancellationToken.None),
            ToolErrorFilter.IsToolFailure(new OperationCanceledException(), cancelled.Token),
            ToolErrorFilter.IsToolFailure(new OperationCanceledException(), CancellationToken.None),
            ToolErrorFilter.IsToolFailure(new InvalidOperationException(), cancelled.Token),
        ];

        Assert.Equal([false, false, true, true], mapped);
    }

    [Theory]
    [InlineData("E110")]
    [InlineData("E15")]
    [InlineData("E89")]
    public void A_coded_failure_of_any_type_keeps_its_code_and_none_of_its_message(string code)
    {
        Exception exception = code switch
        {
            "E110" => new EndOfStreamException("E110: read past end of buffer at 4 (+8); C:\\Users\\someone\\b.mxd"),
            "E15" => new NotSupportedException("E15: DPS for C:\\Users\\someone requires a later port"),
            _ => new NotSupportedException("E89: X needs powerset 3, which assembly_entities.json does not hold; C:\\Users\\someone"),
        };

        string error = ToolErrors.Describe(exception, name => new ToolArgument(name, Value: null));

        Assert.Equal(McpHarness.Error(code), error);
    }

    [Fact]
    public void A_schema_type_the_check_does_not_know_is_refused()
    {
        using JsonDocument schema = JsonDocument.Parse("""{"type":"object","properties":{"flag":{"type":"boolean"}}}""");
        using JsonDocument sent = JsonDocument.Parse("true");

        EngineException refusal = Assert.Throws<EngineException>(() => ToolArgumentCheck.Require(schema.RootElement, new Dictionary<string, JsonElement>(StringComparer.Ordinal) { ["flag"] = sent.RootElement }));

        Assert.Equal(("flag", "a JSON boolean"), (refusal.Argument, refusal.Expected));
    }

    [Fact]
    public async Task Every_type_a_tool_schema_names_has_a_fixed_expected_value()
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);
        IList<McpClientTool> tools = await harness.Client.ListToolsAsync(cancellationToken: TestContext.Current.CancellationToken).ConfigureAwait(true);

        string[] phrases = [.. tools.SelectMany(tool => Types(tool.JsonSchema)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];

        Assert.All(phrases, phrase => Assert.Contains(phrase, ErrorCodeTable.ExpectedValues));
    }

    private static IEnumerable<string> Types(JsonElement schema)
    {
        if (!schema.TryGetProperty("properties", out JsonElement properties))
        {
            return [];
        }

        return properties.EnumerateObject().SelectMany(property =>
        {
            JsonElement type = property.Value.GetProperty("type");
            string[] names = type.ValueKind == JsonValueKind.Array ? [.. type.EnumerateArray().Select(name => name.GetString()!)] : [type.GetString()!];
            return Types(property.Value).Append("a JSON " + string.Join(" or ", names));
        });
    }
}
