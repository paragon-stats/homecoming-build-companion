using System.Text.Json;
using System.Text.Json.Nodes;

using CohEngine.Core.Diagnostics;
using CohEngine.TestSupport;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace CohEngine.Mcp.Tests;

public sealed class ToolErrorTextTests
{
    private const string Slotted = "shield_scrapper_set_bonuses";

    private const string Bane = "reference/arachnos-soldier/bane-mace/bane-leviathan.mbd";

    private const string E164 = "E164: a path the tool needs was not given, does not exist, or is a directory where a file is needed";

    private const string BuildDirFix = "give buildDir as an existing Mids dump directory not at the filesystem root, or as an existing .mbd file for check_legality, check_hard_limits and check_slotting";

    private const string E231 = "E231: an argument is missing, is not one the tool takes, or is not of the type or value the tool's input schema gives";

    private const string E231Fix = "send every argument the tool's input schema requires and no other, each of the type and value it gives, to a tool that is on offer";

    private const string E72Fix = "give buildDir as a complete Mids dump directory and midsDir, by default two levels above buildDir, as the directory holding the shared dumps, and re-dump the build if a file is damaged";

    [Fact]
    public async Task A_missing_build_directory_names_the_argument_and_the_value_as_sent_with_the_fix_for_build_dir()
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);

        string error = await harness.CallErrorAsync("check_legality", ("buildDir", "no-such-build")).ConfigureAwait(true);

        Assert.Equal($"{E164}; argument \"buildDir\" is \"no-such-build\"; {BuildDirFix}", error);
    }

    [Fact]
    public async Task A_mbd_given_to_chain_is_e180_with_its_fixed_fix()
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);
        string mbd = BuildFileFixtures.Sample(Bane);

        string error = await harness.CallErrorAsync("chain", ("buildDir", mbd)).ConfigureAwait(true);

        Assert.Equal($"E180: the tool computes from a Mids dump and was given a .mbd file, which holds no power effects; argument \"buildDir\" is {JsonSerializer.Serialize(mbd)}; give the build's Mids dump directory as buildDir, or call check_legality, check_hard_limits or check_slotting, which take a .mbd", error);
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

        Assert.Equal("E65: a file the attack-chain planner reads is missing, or the form asked for is not one of the build's; expected file archetypes.json; give buildDir as a Mids dump directory holding totals.json, and midsDir, by default two levels above buildDir, as the shared dump directory holding archetypes.json", error);
    }

    [Fact]
    public async Task An_unknown_form_is_e65_naming_options_form_and_what_it_must_be()
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);

        string error = await harness.CallErrorAsync("chain", ("buildDir", McpHarness.BuildDir(Slotted)), ("options", new JsonObject { ["form"] = "Nope" })).ConfigureAwait(true);

        Assert.Equal("E65: a file the attack-chain planner reads is missing, or the form asked for is not one of the build's; argument \"options.form\" is \"Nope\"; expected one of the build's forms, or nothing for its own; send options.form as one of the build's forms, or leave it out to plan the build's own", error);
    }

    [Fact]
    public async Task A_zero_standoff_is_e70_naming_the_option_and_its_value()
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);

        string error = await harness.CallErrorAsync("chain", ("buildDir", McpHarness.BuildDir(Slotted)), ("options", new JsonObject { ["standoff"] = 0 })).ConfigureAwait(true);

        Assert.Equal("E70: the ranged standoff is not a positive number of feet; argument \"options.standoff\" is \"0\"; send options.standoff as a number of feet above 0, or leave it out", error);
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
    [InlineData("missing", "check_legality", """{}""", "\"buildDir\"", ErrorCodeTable.Required)]
    [InlineData("wrong type", "chain", """{"buildDir":42}""", "\"buildDir\" is \"42\"", "a JSON string")]
    [InlineData("unknown", "chain", """{"buildDir":"b","bogus":"melee"}""", "\"bogus\" is \"melee\"", ErrorCodeTable.NoSuchArgument)]
    [InlineData("an option given flat", "chain", """{"buildDir":"b","stance":"melee"}""", "\"stance\" is \"melee\"", ErrorCodeTable.MemberOfOptions)]
    [InlineData("unknown to a tool with no arguments", "rules", """{"buildDir":"b"}""", "\"buildDir\" is \"b\"", ErrorCodeTable.NoSuchArgument)]
    [InlineData("options not an object", "chain", """{"buildDir":"b","options":"ranged"}""", "\"options\" is \"ranged\"", "a JSON object or null")]
    [InlineData("member of the wrong type", "chain", """{"buildDir":"b","options":{"standoff":"30"}}""", "\"options.standoff\" is \"30\"", "a JSON number or null")]
    [InlineData("number too large", "chain", """{"buildDir":"b","options":{"standoff":1e400}}""", "\"options.standoff\" is \"1e400\"", "a JSON number or null")]
    [InlineData("unknown member", "chain", """{"buildDir":"b","options":{"Stance":"melee"}}""", "\"options.Stance\" is \"melee\"", ErrorCodeTable.NoSuchArgument)]
    [InlineData("choice", "chain", """{"buildDir":"B","options":{"stance":"side"}}""", "\"options.stance\" is \"side\"", "one of melee, ranged, hybrid, all")]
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
    [InlineData("a\0b", "a\\u0000b")]
    [InlineData("a\nb\r\tc", "a\\nb\\r\\tc")]
    [InlineData("a\"b\\c", "a\\u0022b\\\\c")]
    public async Task A_control_character_quote_or_backslash_in_an_argument_is_escaped_so_the_error_stays_one_line(string value, string shown)
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);

        string error = await harness.CallErrorAsync("totals", ("buildDir", value)).ConfigureAwait(true);

        Assert.Equal($"{E164}; argument \"buildDir\" is \"{shown}\"; {BuildDirFix}", error);
    }

    [Theory]
    [InlineData("a'; expected file totals.json; give nothing")]
    [InlineData("a\"; expected file totals.json; give nothing")]
    [InlineData("x\n; argument \"midsDir\"")]
    public async Task A_value_that_imitates_the_servers_clauses_stays_inside_its_quoting(string value)
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);

        string error = await harness.CallErrorAsync("totals", ("buildDir", value)).ConfigureAwait(true);

        // The echo is one JSON string literal: parsed back, it is the value, and what is left is the server's own text.
        string literal = error[(E164.Length + "; argument \"buildDir\" is ".Length)..^(BuildDirFix.Length + 2)];
        Assert.Equal((value, $"{E164}; argument \"buildDir\" is {literal}; {BuildDirFix}"), (JsonSerializer.Deserialize<string>(literal), error));
        Assert.All(literal, character => Assert.InRange(character, ' ', '~'));
    }

    [Fact]
    public void An_echo_is_printable_ascii_with_every_other_character_escaped()
    {
        string value = "caf" + (char)0xE9 + (char)0x2028 + (char)0x202E + "'<&>" + char.ConvertFromUtf32(0x1F600);

        string error = ToolErrorText.Compose(ErrorCodes.E164, new ToolArgument("buildDir", value), expected: null);

        Assert.Contains("is \"caf" + Escaped(0xE9, 0x2028, 0x202E, 0x27, 0x3C, 0x26, 0x3E, 0xD83D, 0xDE00) + "\";", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0xDC00, "", "")]
    [InlineData(0xD83D, "ok", "")]
    [InlineData(0xD800, "", "x")]
    public void A_lone_surrogate_in_a_name_or_a_value_is_sent_as_the_replacement_character(int unit, string before, string after)
    {
        string text = before + (char)unit + after;

        string error = ToolErrorText.Compose(ErrorCodes.E231, new ToolArgument(text, text), ErrorCodeTable.NoSuchArgument);

        string shown = '"' + before + Escaped(0xFFFD) + after + '"';
        Assert.Equal($"{E231}; argument {shown} is {shown}; expected {ErrorCodeTable.NoSuchArgument}; {E231Fix}", error);
    }

    [Fact]
    public async Task A_40000_character_argument_is_cut_to_200_characters_with_a_fixed_note()
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);

        string error = await harness.CallErrorAsync("totals", ("buildDir", new string('x', 40_000))).ConfigureAwait(true);

        Assert.Equal($"{E164}; argument \"buildDir\" is \"{new string('x', 200)}\" (cut to 200 of 40000 characters); {BuildDirFix}", error);
    }

    [Fact]
    public void A_cut_never_splits_a_surrogate_pair()
    {
        string value = new string('x', 199) + char.ConvertFromUtf32(0x1F600) + "y";

        string error = ToolErrorText.Compose(ErrorCodes.E164, new ToolArgument("buildDir", value), expected: null);

        Assert.Contains($"\"{new string('x', 199)}\" (cut to 199 of 202 characters)", error, StringComparison.Ordinal);
    }

    [Fact]
    public void A_code_the_table_does_not_hold_and_an_expected_text_outside_the_fixed_sets_are_not_echoed()
    {
        string error = ToolErrorText.Compose("E999", argument: null, expected: "C:\\Users\\someone\\totals.json");

        Assert.Equal(ToolErrorText.LastResort, error);
    }

    [Fact]
    public void An_internal_failure_is_e232_with_none_of_its_message()
    {
        CallToolResult result = ToolErrorFilter.Refusal(new InvalidOperationException("secret C:\\Users\\someone\\x"), arguments: null, NullLogger.Instance, "totals", detail: false);

        Assert.Equal((true, "E232: the server failed while running the tool, for a reason it does not send to clients; call the tool again, and if it fails the same way, ask the server's operator to run the matching coh-engine command, which prints the cause"), (result.IsError, Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text));
    }

    [Fact]
    public void A_call_with_no_arguments_names_the_argument_without_a_value()
    {
        CallToolResult result = ToolErrorFilter.Refusal(new EngineException("E164: buildDir 'C:\\x' does not exist") { Argument = "buildDir" }, arguments: null, NullLogger.Instance, "totals", detail: false);

        Assert.Equal(McpHarness.Error(ErrorCodes.E164, "buildDir"), Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text);
    }

    [Fact]
    public void A_failure_while_composing_or_logging_is_answered_with_the_fixed_e232_text()
    {
        CallToolResult result = ToolErrorFilter.Refusal(new EngineException("E164: x") { Argument = "buildDir" }, arguments: null, new LogLines(fail: true), "totals", detail: false);

        Assert.Equal((true, ToolErrorText.LastResort), (result.IsError, Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text));
    }

    [Fact]
    public void By_default_a_failure_logs_one_line_with_the_tool_the_code_and_the_exception_type_only()
    {
        LogLines log = new(fail: false);

        _ = ToolErrorFilter.Refusal(new EngineException("E164: buildDir 'C:\\Users\\someone\\b' does not exist") { Argument = "buildDir" }, arguments: null, log, "totals", detail: false);

        Assert.Equal(["tool totals failed with E164 (EngineException)"], log.Lines);
    }

    [Fact]
    public void With_detail_switched_on_the_full_exception_is_logged_too_on_one_line()
    {
        LogLines log = new(fail: false);

        _ = ToolErrorFilter.Refusal(new EngineException("E164: buildDir 'C:\\Users\\someone\\a\nb' does not exist"), arguments: null, log, "totals", detail: true);

        Assert.Equal(
            ["tool totals failed with E164 (EngineException)", "tool totals failure in detail: CohEngine.Core.Diagnostics.EngineException: E164: buildDir 'C:\\\\Users\\\\someone\\\\a\\nb' does not exist"],
            log.Lines);
    }

    [Fact]
    public void Only_a_protocol_error_input_required_and_a_cancellation_the_client_asked_for_keep_the_sdks_handling()
    {
        using CancellationTokenSource cancelled = new();
        cancelled.Cancel();

        bool[] mapped =
        [
            ToolErrorFilter.IsToolFailure(new McpProtocolException("bad"), CancellationToken.None),
            ToolErrorFilter.IsToolFailure(new InputRequiredException(new InputRequiredResult()), CancellationToken.None),
            ToolErrorFilter.IsToolFailure(new OperationCanceledException(), cancelled.Token),
            ToolErrorFilter.IsToolFailure(new OperationCanceledException(), CancellationToken.None),
            ToolErrorFilter.IsToolFailure(new InvalidOperationException(), cancelled.Token),
        ];

        Assert.Equal([false, false, false, true, true], mapped);
    }

    [Theory]
    [InlineData("E110")]
    [InlineData("E15")]
    [InlineData("E89")]
    public void A_coded_failure_of_any_type_keeps_its_code_when_the_table_has_it_and_none_of_its_message(string code)
    {
        Exception exception = code switch
        {
            "E110" => new EndOfStreamException("E110: read past end of buffer at 4 (+8); C:\\Users\\someone\\b.mxd"),
            "E15" => new NotSupportedException("E15: DPS for C:\\Users\\someone requires a later port"),
            _ => new NotSupportedException("E89: X needs powerset 3, which assembly_entities.json does not hold; C:\\Users\\someone"),
        };

        string error = ToolErrorText.Describe(exception, _ => null);

        // E110 and E15 no tool raises, so they have no row and fall back to E232.
        Assert.Equal(McpHarness.Error(ErrorCodeTable.Rows.ContainsKey(code) ? code : ErrorCodes.E232), error);
    }

    [Fact]
    public async Task Every_type_a_tool_schema_names_has_a_fixed_expected_value()
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);
        IList<McpClientTool> tools = await harness.Client.ListToolsAsync(cancellationToken: TestContext.Current.CancellationToken).ConfigureAwait(true);

        string[] phrases = [.. tools.SelectMany(tool => Types(tool.JsonSchema)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];

        Assert.All(phrases, phrase => Assert.Contains(phrase, ErrorCodeTable.ExpectedValues));
    }

    private static string Escaped(params int[] units)
    {
        return string.Concat(units.Select(unit => "\\u" + unit.ToString("X4", System.Globalization.CultureInfo.InvariantCulture)));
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

    /// <summary>Keeps every formatted log line, or throws on every one.</summary>
    private sealed class LogLines(bool fail) : ILogger
    {
        public List<string> Lines { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (fail)
            {
                throw new InvalidOperationException("the log is closed");
            }

            Lines.Add(formatter(state, exception));
        }
    }
}
