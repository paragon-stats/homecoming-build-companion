using System.Net;

using CohEngine.Cli.Ask;
using CohEngine.Core.BuildFile;
using CohEngine.Core.Registry;
using CohEngine.TestSupport;

namespace CohEngine.Cli.Tests.Ask;

/// <summary><c>ask</c> end to end against canned provider replies; no network and no live model.</summary>
public sealed class AskCommandTests : IDisposable
{
    // No test sets this variable, so the machine's ANTHROPIC_BASE_URL cannot reach these runs.
    internal const string UnsetBaseUrlVariable = "COH_ASK_TEST_BASE_URL_UNSET";

    private const string Answer = "The build is a Scrapper and every metric was computed.";
    private const string Question = "Which class is this build?";

    private const string TestKey = "sk-test-secret-value";

    private const string Usage = "usage: coh-engine ask --build <dump-dir|file.mbd> --model NAME [--mids-dir DIR] [--provider anthropic|openai|mistral|local] [--base-url URL] [--api-key-env NAME] [--] <question>";

    private static readonly FixtureStore Store = FixtureStore.Locate(AppContext.BaseDirectory);
    private static readonly string Dump = Path.Join(Store.MidsDirectory, "builds", "shield_scrapper_set_bonuses");
    private static readonly string Bane = BuildFileFixtures.Sample("reference/arachnos-soldier/bane-mace/bane-leviathan.mbd");

    private readonly string scratch = Directory.CreateTempSubdirectory("coh-ask").FullName;

    public void Dispose()
    {
        Directory.Delete(scratch, recursive: true);
    }

    [Fact]
    public async Task The_model_asks_for_a_tool_gets_the_engines_result_and_answers_over_anthropic()
    {
        WithKey("COH_ASK_TEST_KEY_A", TestKey);
        SequenceHandler handler = new(HttpStatusCode.OK, Fixture("anthropic-tool-use-score.json"), Fixture("anthropic-answer.json"));

        (int exit, string output, string error) = await RunAsync(handler, source: null, Args("anthropic", "COH_ASK_TEST_KEY_A", Dump));

        Assert.Equal((0, Answer + "\n", string.Empty), (exit, output, error));
        Assert.Equal(2, handler.Sent.Count);
        Assert.Contains("\"name\":\"score\"", handler.Sent[0], StringComparison.Ordinal);
        Assert.Contains(Question, handler.Sent[0], StringComparison.Ordinal);
        Assert.Contains("toolu_ask_01", handler.Sent[1], StringComparison.Ordinal);
        Assert.Contains("tool_result", handler.Sent[1], StringComparison.Ordinal);
        Assert.Contains("Class_Scrapper", handler.Sent[1], StringComparison.Ordinal);
        Assert.DoesNotContain(TestKey, handler.Sent[1], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("openai")]
    [InlineData("mistral")]
    public async Task The_same_loop_runs_over_the_openai_compatible_providers(string provider)
    {
        string variable = "COH_ASK_TEST_KEY_" + provider.ToUpperInvariant();
        WithKey(variable, TestKey);
        SequenceHandler handler = new(HttpStatusCode.OK, Fixture("openai-tool-call-score.json"), Fixture("openai-answer.json"));

        (int exit, string output, string error) = await RunAsync(handler, source: null, Args(provider, variable, Dump));

        Assert.Equal((0, Answer + "\n", string.Empty), (exit, output, error));
        Assert.Equal(2, handler.Sent.Count);
        Assert.Contains("call_ask_01", handler.Sent[1], StringComparison.Ordinal);
        Assert.Contains("Class_Scrapper", handler.Sent[1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_local_server_needs_no_key_and_takes_a_base_url()
    {
        SequenceHandler handler = new(HttpStatusCode.OK, Fixture("openai-answer.json"));

        (int exit, string output, _) = await RunAsync(handler, source: null, Question, "--provider", "local", "--build", Dump, "--model", "llama3", "--base-url", "http://localhost:8080/v1");

        Assert.Equal((0, Answer + "\n"), (exit, output));
        Assert.Contains("\"model\":\"llama3\"", Assert.Single(handler.Sent), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_bare_mbd_gets_the_rules_and_validate_tools()
    {
        WithKey("COH_ASK_TEST_KEY_MBD", TestKey);
        SequenceHandler handler = new(HttpStatusCode.OK, Fixture("anthropic-tool-use-validate.json"), Fixture("anthropic-answer.json"));

        using TempTree tree = new();
        tree.CopyFiles(Store.MidsDirectory, "shared");
        string build = Path.Join(Directory.CreateDirectory(tree.FullPath("shared/builds")).FullName, "x.mbd");
        File.Copy(Bane, build);

        (int exit, string output, _) = await RunAsync(handler, new MbdBuildSource(), Args("anthropic", "COH_ASK_TEST_KEY_MBD", build));

        Assert.Equal((0, Answer + "\n"), (exit, output));
        Assert.Contains("\"name\":\"validate\"", handler.Sent[0], StringComparison.Ordinal);
        Assert.DoesNotContain("\"name\":\"score\"", handler.Sent[0], StringComparison.Ordinal);
        Assert.Contains("toolu_ask_02", handler.Sent[1], StringComparison.Ordinal);
        Assert.Contains("tool_result", handler.Sent[1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_unknown_tool_and_a_tool_missing_its_argument_go_back_to_the_model_as_error_text()
    {
        WithKey("COH_ASK_TEST_KEY_B", TestKey);
        SequenceHandler handler = new(HttpStatusCode.OK, Fixture("anthropic-tool-use-unknown.json"), Fixture("anthropic-answer.json"));

        (int exit, _, _) = await RunAsync(handler, source: null, Args("anthropic", "COH_ASK_TEST_KEY_B", Dump));

        Assert.Equal(0, exit);
        string sent = handler.Sent[1].Replace("\\" + "u0022", "\"", StringComparison.Ordinal).Replace("\\\"", "\"", StringComparison.Ordinal);
        Assert.Contains("error: E231: an argument is missing", sent, StringComparison.Ordinal);
        Assert.Contains("gives; argument \"name\" is \"no_such_tool\"; expected the name of a tool on offer; send every argument", sent, StringComparison.Ordinal);
        Assert.Contains("gives; argument \"fullName\"; expected a value, because the argument is required; send every argument", sent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_model_that_never_stops_calling_tools_ends_at_the_round_limit()
    {
        WithKey("COH_ASK_TEST_KEY_C", TestKey);
        SequenceHandler handler = new(HttpStatusCode.OK, Fixture("anthropic-tool-use-score.json"));

        (int exit, string output, string error) = await RunAsync(handler, source: null, Args("anthropic", "COH_ASK_TEST_KEY_C", Dump));

        Assert.Equal((1, string.Empty), (exit, output));
        Assert.StartsWith($"error: {AskErrorCodes.RoundLimit}: the model was still calling tools after {AskCommand.MaxRounds} rounds", error, StringComparison.Ordinal);
        Assert.Equal(AskCommand.MaxRounds, handler.Sent.Count);
    }

    [Theory]
    [InlineData("anthropic", "E140")]
    [InlineData("openai", "E130")]
    public async Task A_missing_key_is_named_and_nothing_is_sent(string provider, string code)
    {
        WithKey("COH_ASK_TEST_KEY_UNSET", value: null);
        SequenceHandler handler = new(HttpStatusCode.OK, Fixture("openai-answer.json"));

        (int exit, string output, string error) = await RunAsync(handler, source: null, Args(provider, "COH_ASK_TEST_KEY_UNSET", Dump));

        Assert.Equal((1, string.Empty), (exit, output));
        Assert.StartsWith($"error: {code}: COH_ASK_TEST_KEY_UNSET is not set", error, StringComparison.Ordinal);
        Assert.Empty(handler.Sent);
    }

    [Fact]
    public async Task An_http_error_is_reported_with_its_code_and_never_echoes_the_key_or_the_body()
    {
        WithKey("COH_ASK_TEST_KEY_D", TestKey);
        SequenceHandler anthropic = new(HttpStatusCode.Unauthorized, AiFixture("error-401.json"));
        SequenceHandler openai = new(HttpStatusCode.InternalServerError, "{\"error\":\"" + TestKey + "\"}");

        (int anthropicExit, _, string anthropicError) = await RunAsync(anthropic, source: null, Args("anthropic", "COH_ASK_TEST_KEY_D", Dump));
        (int openaiExit, _, string openaiError) = await RunAsync(openai, source: null, Args("openai", "COH_ASK_TEST_KEY_D", Dump));

        Assert.Equal((1, 1), (anthropicExit, openaiExit));
        Assert.StartsWith("error: E131: Anthropic API 401 authentication_error", anthropicError, StringComparison.Ordinal);
        Assert.StartsWith("error: E131: the provider returned HTTP 500", openaiError, StringComparison.Ordinal);
        Assert.DoesNotContain(TestKey, anthropicError + openaiError, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_unreachable_server_and_a_reply_that_is_not_json_are_a_provider_reply_error()
    {
        WithKey("COH_ASK_TEST_KEY_E", TestKey);

        (int downExit, _, string downError) = await RunAsync(new ThrowingHandler(), source: null, Args("anthropic", "COH_ASK_TEST_KEY_E", Dump));
        (int garbledExit, _, string garbledError) = await RunAsync(new SequenceHandler(HttpStatusCode.OK, "this is not JSON"), source: null, Args("anthropic", "COH_ASK_TEST_KEY_E", Dump));

        Assert.Equal((1, 1), (downExit, garbledExit));
        Assert.StartsWith($"error: {AskErrorCodes.ProviderReply}: the provider did not give a usable reply (HttpRequestException)", downError, StringComparison.Ordinal);
        Assert.StartsWith($"error: {AskErrorCodes.ProviderReply}: the provider did not give a usable reply (JsonException)", garbledError, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_bad_base_url_is_named()
    {
        WithKey("COH_ASK_TEST_KEY_F", TestKey);

        (int exit, _, string error) = await RunAsync(new ThrowingHandler(), source: null, Question, "--build", Dump, "--api-key-env", "COH_ASK_TEST_KEY_F", "--model", "m", "--base-url=ftp://example.test");

        Assert.Equal(1, exit);
        Assert.Equal("error: E132: base URL 'ftp://example.test' is not an absolute http(s) URL; pass --base-url https://host" + "\n", error);
    }

    [Fact]
    public async Task A_build_that_cannot_be_read_exits_with_its_own_code()
    {
        WithKey("COH_ASK_TEST_KEY_G", TestKey);
        string garbled = Path.Join(scratch, "broken.mbd");
        await File.WriteAllTextAsync(garbled, "not a build", TestContext.Current.CancellationToken);
        SequenceHandler handler = new(HttpStatusCode.OK, Fixture("anthropic-answer.json"));
        MbdBuildSource source = new();

        (int missingExit, _, string missingError) = await RunAsync(handler, source, Args("anthropic", "COH_ASK_TEST_KEY_G", Path.Join(scratch, "no-such-build")));
        (int brokenExit, _, string brokenError) = await RunAsync(handler, source, [.. Args("anthropic", "COH_ASK_TEST_KEY_G", garbled), "--mids-dir", Store.MidsDirectory]);
        (int noSourceExit, _, string noSourceError) = await RunAsync(handler, source: null, Args("anthropic", "COH_ASK_TEST_KEY_G", Bane));

        Assert.Equal((1, 1, 1), (missingExit, brokenExit, noSourceExit));
        Assert.Equal($"error: E164: --build '{Path.Join(scratch, "no-such-build")}' does not exist; give an existing directory\n", missingError);
        Assert.StartsWith($"error: E118: {garbled}", brokenError, StringComparison.Ordinal);
        Assert.Equal($"error: E72: cannot read {Bane}: .mbd validation is not available in this build; ask about a Mids dump directory instead\n", noSourceError);
        Assert.Empty(handler.Sent);
    }

    [Theory]
    [InlineData("the following arguments are required: question; give the question to ask as one argument, quoted, before or after the options", "--build", "x", "--model", "m")]
    [InlineData("the following arguments are required: --build; give --build with the build's Mids dump directory or .mbd file", "q", "--model", "m")]
    [InlineData("the following arguments are required: --model; give --model with the name of the model to ask", "q", "--build", "x")]
    [InlineData("argument --provider: invalid choice: 'gemini'; choose one of anthropic, openai, mistral, local", "q", "--build", "x", "--model", "m", "--provider", "gemini")]
    [InlineData("unrecognized arguments: --stream; remove it, or use one of --build, --mids-dir, --provider, --model, --base-url, --api-key-env", "q", "--build", "x", "--model", "m", "--stream")]
    [InlineData("unrecognized arguments: second; remove it, or use one of --build, --mids-dir, --provider, --model, --base-url, --api-key-env", "q", "second", "--build", "x", "--model", "m")]
    [InlineData("argument --api-key-env: expected one argument; give a value after --api-key-env", "q", "--build", "x", "--model", "m", "--api-key-env")]
    [InlineData("argument --mids-dir: expected one argument; give a value after --mids-dir", "q", "--build", "x", "--model", "m", "--mids-dir")]
    public async Task A_bad_command_line_is_a_usage_error(string problem, params string[] args)
    {
        (int exit, string output, string error) = await RunAsync(new ThrowingHandler(), source: null, args);

        Assert.Equal((2, string.Empty, $"{Usage}\ncoh-engine ask: error: E230: {problem}\n"), (exit, output, error));
    }

    [Theory]
    [InlineData("--help")]
    [InlineData("-h")]
    public async Task Help_prints_the_usage_and_exits_0(string flag)
    {
        Assert.Equal((0, Usage + "\n", string.Empty), await RunAsync(new ThrowingHandler(), source: null, flag));
    }

    [Fact]
    public async Task A_mbd_outside_a_dump_tree_is_refused_naming_the_default_and_the_flag_before_any_model_call()
    {
        SequenceHandler handler = new(HttpStatusCode.OK, Fixture("anthropic-answer.json"));
        string build = Path.Join(Directory.CreateDirectory(Path.Join(scratch, "a", "b")).FullName, "x.mbd");
        File.Copy(Bane, build);

        (int exit, _, string error) = await RunAsync(handler, new MbdBuildSource(), Args("anthropic", "COH_ASK_TEST_KEY_DEFAULT", build));

        Assert.Equal((1, $"error: E72: cannot read the default shared dump directory {Path.Join(scratch, "a")}, two levels above {build}, which holds no enhancements.json; pass --mids-dir <dir> with the shared dumps\n"), (exit, error));
        Assert.Empty(handler.Sent);
    }

    [Fact]
    public async Task A_mbd_outside_a_dump_tree_is_validated_against_the_given_mids_directory()
    {
        WithKey("COH_ASK_TEST_KEY_MIDS", TestKey);
        SequenceHandler handler = new(HttpStatusCode.OK, Fixture("anthropic-tool-use-validate.json"), Fixture("anthropic-answer.json"));
        string build = Path.Join(Directory.CreateDirectory(Path.Join(scratch, "c", "d")).FullName, "x.mbd");
        File.Copy(Bane, build);

        (int exit, string output, _) = await RunAsync(handler, new MbdBuildSource(), [.. Args("anthropic", "COH_ASK_TEST_KEY_MIDS", build), "--mids-dir", Store.MidsDirectory]);

        Assert.Equal((0, Answer + "\n"), (exit, output));
        Assert.Contains("tool_result", handler.Sent[1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_mids_directory_flag_beats_the_derived_default_for_a_dump_directory()
    {
        WithKey("COH_ASK_TEST_KEY_BEATS", TestKey);
        SequenceHandler handler = new(HttpStatusCode.OK, Fixture("anthropic-answer.json"));
        using TempTree tree = new();
        string build = tree.CopyFiles(Path.Join(Store.MidsDirectory, "builds", "shield_scrapper_set_bonuses"), "empty/builds/b");

        (int defaultExit, _, string defaultError) = await RunAsync(handler, source: null, Args("anthropic", "COH_ASK_TEST_KEY_BEATS", build));
        (int flagExit, string flagOutput, _) = await RunAsync(handler, source: null, [.. Args("anthropic", "COH_ASK_TEST_KEY_BEATS", build), "--mids-dir", Store.MidsDirectory]);

        Assert.Equal((1, $"error: E72: cannot read the default shared dump directory {tree.FullPath("empty")}, two levels above {build}, which holds no enhancements.json; pass --mids-dir <dir> with the shared dumps\n"), (defaultExit, defaultError));
        Assert.Equal((0, Answer + "\n"), (flagExit, flagOutput));
    }

    [Fact]
    public async Task A_mids_dir_that_does_not_exist_is_e164_naming_the_argument_and_the_path_before_any_request()
    {
        WithKey("COH_ASK_TEST_KEY_MISSING_MIDS", TestKey);
        string missing = Path.Join(Store.Root, "no-such-mids");

        (int exit, string output, string error) = await RunAsync(new ThrowingHandler(), source: null, [.. Args("anthropic", "COH_ASK_TEST_KEY_MISSING_MIDS", Dump), "--mids-dir", missing]);

        Assert.Equal((1, string.Empty, $"error: E164: --mids-dir '{missing}' does not exist; give an existing directory\n"), (exit, output, error));
    }

    [Fact]
    public async Task Ask_ends_its_lines_with_lf_whatever_the_writer_uses()
    {
        using StringWriter output = new() { NewLine = "\r\n" };
        using StringWriter error = new() { NewLine = "\r\n" };

        int exit = await AskCommand.RunAsync([Question, "--build", Path.Join(Store.Root, "no-such-build"), "--model", "m"], output, error, mbdSource: null, new ThrowingHandler(), UnsetBaseUrlVariable, TestContext.Current.CancellationToken);

        string reported = error.ToString();
        Assert.Equal((1, false, true), (exit, reported.Contains('\r', StringComparison.Ordinal), reported.EndsWith('\n')));
    }

    private static string Fixture(string name)
    {
        return File.ReadAllText(Path.Join(Store.Root, "ai", "ask", name));
    }

    private static string AiFixture(string name)
    {
        return File.ReadAllText(Path.Join(Store.Root, "ai", "anthropic", name));
    }

    private static async Task<(int Exit, string Output, string Error)> RunAsync(HttpMessageHandler handler, IMbdBuildSource? source, params string[] args)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        int exit = await AskCommand.RunAsync(args, output, error, source, handler, UnsetBaseUrlVariable, TestContext.Current.CancellationToken).ConfigureAwait(false);
        return (exit, output.ToString(), error.ToString());
    }

    private static string[] Args(string provider, string keyVariable, string build, string extra = "--model=test-model")
    {
        return [Question, "--provider", provider, "--build", build, "--api-key-env", keyVariable, extra];
    }

    private static void WithKey(string variable, string? value)
    {
        Environment.SetEnvironmentVariable(variable, value);
    }
}
