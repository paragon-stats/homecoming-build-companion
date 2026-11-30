using CohEngine.Core;
using CohEngine.TestSupport;

namespace CohEngine.Cli.Tests;

public sealed class CliRunnerTests
{
    private const string Build = "{repo}/tests/fixtures/mids/builds/shield_scrapper_set_bonuses";

    private static readonly FixtureStore Store = FixtureStore.Locate(AppContext.BaseDirectory);

    [Fact]
    public void Version_prints_the_engine_version()
    {
        using StringWriter output = new();
        using StringWriter error = new();

        int code = CliRunner.Run(["--version"], output, error);

        Assert.Equal(0, code);
        Assert.Equal("coh-engine " + EngineInfo.Version + "\n", output.ToString());
        Assert.Equal(string.Empty, error.ToString());
    }

    [Theory]
    [InlineData("--help")]
    [InlineData("-h")]
    public void Help_prints_one_line_of_usage(string flag)
    {
        using StringWriter output = new();
        using StringWriter error = new();

        int code = CliRunner.Run([flag], output, error);

        Assert.Equal(0, code);
        Assert.StartsWith("usage: coh-engine", output.ToString(), StringComparison.Ordinal);
        Assert.Contains("ask --build BUILD --model NAME [--mids-dir DIR] [--provider anthropic|openai|mistral|local] [--base-url URL] [--api-key-env NAME] [--] <question>", output.ToString(), StringComparison.Ordinal);
        Assert.Equal(string.Empty, error.ToString());
    }

    [Theory]
    [InlineData("rules", "usage: coh-engine rules")]
    [InlineData("validate", "usage: coh-engine validate <build> [--mids-dir DIR] [--format text|json] [--slotting] [--expect NAME=VALUE]... (a claim holds when the number, rounded half away from zero to the claim's own decimal places, equals it)")]
    [InlineData("score", "usage: coh-engine score BUILD_DIR [--mids-dir DIR] [--attribmod PATH] [--maths PATH]")]
    [InlineData("chain", "usage: coh-engine chain build_dir [--mids-dir DIR] [--clicksoff-dir DIR] [--canonical DIR] [--mids-db DIR] [--stance {melee,ranged,hybrid,all}] [--form FORM] [--target TARGET] [--move {run,jump,fly}] [--standoff FT] [--assume KEY=VALUE] [--format {text,json}]")]
    [InlineData("extract-canonical", "usage: coh-engine extract-canonical [--zip ZIP] [--out-dir DIR] [--force]")]
    [InlineData("patch-notes", "usage: coh-engine patch-notes [--out OUT] [--source {release-notes,forum-beta,paragonwiki}] [--delay DELAY] [--user-agent USER_AGENT] [--canonical CANONICAL] [--cache CACHE] [--reparse]")]
    [InlineData("source-manifest", "usage: coh-engine source-manifest [--source-root PATH] [--out OUT]")]
    public void Help_after_a_command_prints_that_commands_usage_and_exits_0(string command, string usage)
    {
        foreach (string flag in new[] { "--help", "-h" })
        {
            using StringWriter output = new() { NewLine = "\r\n" };
            using StringWriter error = new();

            int code = CliRunner.Run([command, flag], output, error);

            Assert.Equal((0, usage + "\n", string.Empty), (code, output.ToString(), error.ToString()));
        }
    }

    [Fact]
    public void Help_after_a_command_line_that_has_more_is_still_a_usage_error()
    {
        using StringWriter output = new();
        using StringWriter error = new();

        int code = CliRunner.Run(["rules", "--help", "extra"], output, error);

        Assert.Equal((2, string.Empty), (code, output.ToString()));
    }

    [Fact]
    public void Extract_canonical_dispatches_to_its_command()
    {
        using StringWriter output = new();
        using StringWriter error = new();

        int code = CliRunner.Run(["extract-canonical", "--bogus"], output, error);

        Assert.Equal(2, code);
        Assert.StartsWith("usage: coh-engine extract-canonical", error.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("unrecognized arguments: --bogus; remove it, or use one of --source-root, --out", "--bogus")]
    [InlineData("unrecognized arguments: extra; remove it, or use one of --source-root, --out", "extra")]
    [InlineData("argument --source-root: expected one argument; give a value after --source-root", "--source-root")]
    [InlineData("argument --out: expected one argument; give a value after --out", "--out")]
    public void A_bad_source_manifest_command_line_prints_usage_and_the_fix_and_exits_2(string problem, string argument)
    {
        using StringWriter output = new();
        using StringWriter error = new();

        int code = CliRunner.Run(["source-manifest", argument], output, error);

        Assert.Equal((2, string.Empty, $"usage: coh-engine source-manifest [--source-root PATH] [--out OUT]\ncoh-engine source-manifest: error: E230: {problem}\n"), (code, output.ToString(), error.ToString()));
    }

    [Theory]
    [InlineData("patch-notes")]
    [InlineData("source-manifest")]
    public void Patch_notes_and_source_manifest_dispatch_to_their_commands(string command)
    {
        using StringWriter output = new();
        using StringWriter error = new();

        int code = CliRunner.Run([command, "--bogus"], output, error);

        Assert.Equal(2, code);
        Assert.StartsWith("usage: coh-engine " + command, error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void A_missing_source_root_is_one_error_line()
    {
        using StringWriter output = new();
        using StringWriter error = new();
        string absent = Path.Join(AppContext.BaseDirectory, "no-such-source-root");

        int code = CliRunner.Run(["source-manifest", "--source-root", absent], output, error);

        Assert.Equal(1, code);
        Assert.Equal($"error: E210: expected a directory at {absent}, which was not found; set --source-root or COH_SOURCE_ROOT" + "\n", error.ToString());
    }

    [Theory]
    [InlineData]
    [InlineData("--version")]
    [InlineData("--help")]
    [InlineData("rules")]
    [InlineData("--bogus")]
    [InlineData("validate")]
    [InlineData("validate", Build)]
    [InlineData("validate", Build, "--format", "json")]
    [InlineData("validate", "no-such-build")]
    [InlineData("score", Build)]
    [InlineData("score")]
    [InlineData("chain", Build, "--stance", "melee")]
    [InlineData("chain", Build, "--stance", "melee", "--format", "json")]
    [InlineData("chain")]
    [InlineData("extract-canonical", "--zip", "no-such.zip")]
    [InlineData("extract-canonical", "--bogus")]
    [InlineData("patch-notes", "--bogus")]
    [InlineData("source-manifest", "--bogus")]
    [InlineData("source-manifest", "--source-root", "no-such-root")]
    [InlineData("chain", "--help")]
    [InlineData("validate", "-h")]
    [InlineData("chain", "no-such-build")]
    [InlineData("score", "x.mbd")]
    [InlineData("extract-canonical", "--zip", "no-such.zip", "--out-dir", "{repo}/README.md")]
    public void Every_command_ends_its_lines_with_lf_whatever_the_writer_uses(params string[] args)
    {
        using StringWriter output = new() { NewLine = "\r\n" };
        using StringWriter error = new() { NewLine = "\r\n" };

        CliRunner.Run([.. args.Select(arg => arg.Replace("{repo}", Store.RepositoryRoot, StringComparison.Ordinal))], output, error);

        string written = output.ToString();
        string reported = error.ToString();
        Assert.Equal((false, false, true), (written.Contains('\r', StringComparison.Ordinal), reported.Contains('\r', StringComparison.Ordinal), (written + reported).EndsWith('\n')));
    }

    [Theory]
    [InlineData("score")]
    [InlineData("validate")]
    public void An_unported_incarnate_path_in_a_real_dump_is_one_coded_line_and_exit_1(string command)
    {
        using TempTree tree = new();
        string build = UnportedDumps.IncarnateGrantPower(tree, Store.MidsDirectory);
        using StringWriter output = new();
        using StringWriter error = new();
        string[] args = command is "score" ? ["score", build, "--mids-dir", Store.MidsDirectory] : ["validate", build, "--mids-dir", Store.MidsDirectory, "--expect", "perma_dom=false"];

        int code = CliRunner.Run(args, output, error);

        Assert.Equal((1, string.Empty, 1, true), (code, output.ToString(), error.ToString().Count(character => character == '\n'), error.ToString().StartsWith("error: E20: incarnate sub-power '", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("chain|samples/builds/x/main.mbd", "E180: build_dir 'samples/builds/x/main.mbd' is a .mbd file, which holds no power effects; give the build's Mids dump directory")]
    [InlineData("score|samples/builds/x/main.mbd", "E180: build_dir 'samples/builds/x/main.mbd' is a .mbd file, which holds no power effects; give the build's Mids dump directory")]
    [InlineData("chain|{tmp}/no such/b", "E164: build_dir '{tmp}/no such/b' does not exist; give an existing directory")]
    [InlineData("score|{tmp}/no such/b", "E164: build_dir '{tmp}/no such/b' does not exist; give an existing directory")]
    [InlineData("validate|{tmp}/no such/b", "E164: build_dir '{tmp}/no such/b' does not exist; give an existing directory")]
    [InlineData("validate|{tmp}/no such/b.mbd", "E164: build_dir '{tmp}/no such/b.mbd' does not exist; give an existing file")]
    [InlineData("chain|{build}|--mids-db|{tmp}/no such", "E164: --mids-db '{tmp}/no such' does not exist; give an existing directory")]
    [InlineData("chain|{build}|--mids-dir|{tmp}/no such", "E164: --mids-dir '{tmp}/no such' does not exist; give an existing directory")]
    [InlineData("score|{build}|--mids-dir|{tmp}/no such", "E164: --mids-dir '{tmp}/no such' does not exist; give an existing directory")]
    public void A_path_in_forward_slashes_is_echoed_as_it_was_given(string command, string message)
    {
        string tmp = Path.GetTempPath().TrimEnd('\\', '/').Replace('\\', '/');
        string build = Build.Replace("{repo}", Store.RepositoryRoot.Replace('\\', '/'), StringComparison.Ordinal);
        string[] args = [.. command.Split('|').Select(arg => arg.Replace("{build}", build, StringComparison.Ordinal).Replace("{tmp}", tmp, StringComparison.Ordinal))];
        using StringWriter output = new();
        using StringWriter error = new();

        int code = CliRunner.Run(args, output, error);

        Assert.Equal((1, string.Empty, $"error: {message.Replace("{tmp}", tmp, StringComparison.Ordinal)}\n"), (code, output.ToString(), error.ToString()));
    }

    [Fact]
    public void Unknown_arguments_print_usage_to_error_and_fail()
    {
        using StringWriter output = new();
        using StringWriter error = new();

        int code = CliRunner.Run(["--bogus"], output, error);

        Assert.Equal(2, code);
        Assert.Equal(string.Empty, output.ToString());
        Assert.StartsWith("usage: coh-engine", error.ToString(), StringComparison.Ordinal);
        Assert.EndsWith("\ncoh-engine: error: E230: unrecognized arguments: --bogus; run one of the commands rules, validate, chain, score, extract-canonical, patch-notes, source-manifest, mcp, ask, or coh-engine --help\n", error.ToString(), StringComparison.Ordinal);
    }
}
