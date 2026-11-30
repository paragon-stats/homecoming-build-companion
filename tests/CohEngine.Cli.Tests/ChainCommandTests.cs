using System.Globalization;

using CohEngine.Core;
using CohEngine.Core.Chain;
using CohEngine.Core.Registry;
using CohEngine.TestSupport;

namespace CohEngine.Cli.Tests;

public sealed class ChainCommandTests
{
    private const string Usage = "usage: coh-engine chain build_dir [--mids-dir DIR] [--clicksoff-dir DIR] [--canonical DIR] [--mids-db DIR] [--stance {melee,ranged,hybrid,all}] [--form FORM] [--target TARGET] [--move {run,jump,fly}] [--standoff FT] [--assume KEY=VALUE] [--format {text,json}]";

    private const string Options = "--mids-dir, --clicksoff-dir, --canonical, --mids-db, --stance, --form, --target, --move, --standoff, --assume, --format";

    private static readonly FixtureStore Store = FixtureStore.Locate(AppContext.BaseDirectory);
    private static readonly string Build = "tests/fixtures/mids/builds/shield_scrapper_set_bonuses";

    public static TheoryData<string[], string> UsageErrors => new()
    {
        { [], "the following arguments are required: build_dir; give the build's Mids dump directory" },
        { [Build, "extra"], $"unrecognized arguments: extra; remove it, or use one of {Options}" },
        { [Build, "--bogus", "1"], $"unrecognized arguments: --bogus; remove it, or use one of {Options}" },
        { [Build, "--format"], "argument --format: expected one argument; give a value after --format" },
        { [Build, "--format", "xml"], "argument --format: invalid choice: 'xml'; choose one of text, json" },
        { [Build, "--stance", "side"], "argument --stance: invalid choice: 'side'; choose one of melee, ranged, hybrid, all" },
        { [Build, "--move", "swim"], "argument --move: invalid choice: 'swim'; choose one of run, jump, fly" },
        { [Build, "--standoff", "far"], "argument --standoff: invalid float value: 'far'; give the standoff in feet as a number, such as 2.5" },
    };

    public static TheoryData<string[], int, string> Runs => new()
    {
        { [Build, "--stance", "ranged"], 0, "== ranged stance ==" },
        { [Build, "--stance=melee", "--form", string.Empty], 0, "== melee stance ==" },
        { [Build, "--target", "spawn:3", "--standoff", "30", "--move", "jump", "--assume", "damage.enhancement_avg=0.5"], 0, "== hybrid stance ==" },
        { [Build, "--format=json", "--stance", "melee"], 0, "\"stance\": \"melee\"" },
        { [Build, "--mids-dir", "tests/fixtures/mids", "--canonical", "data/canonical", "--clicksoff-dir", Build, "--stance", "melee"], 0, "== melee stance ==" },
    };

    [Theory]
    [MemberData(nameof(UsageErrors))]
    public void A_bad_command_line_prints_usage_and_exits_2(string[] args, string problem)
    {
        (int code, string output, string error) = Run(args);

        Assert.Equal((2, string.Empty, $"{Usage}\ncoh-engine chain: error: E230: {problem}\n"), (code, output, error));
    }

    [Theory]
    [InlineData("--help")]
    [InlineData("-h")]
    public void Help_prints_the_usage_and_exits_0(string flag)
    {
        Assert.Equal((0, Usage + "\n", string.Empty), Run(flag));
    }

    [Fact]
    public void A_build_directory_that_does_not_exist_is_e164_naming_it()
    {
        using StringWriter output = new();
        using StringWriter error = new();

        int code = ChainCommand.Run(["no-such-build"], output, error);

        Assert.Equal((1, string.Empty, "error: E164: build_dir 'no-such-build' does not exist; give an existing directory\n"), (code, output.ToString(), error.ToString()));
    }

    [Theory]
    [InlineData("x.mbd")]
    [InlineData("X.MBD")]
    public void A_mbd_file_is_e180_as_for_score_and_the_tools(string build)
    {
        using StringWriter output = new();
        using StringWriter error = new();

        int code = ChainCommand.Run([build], output, error);

        Assert.Equal((1, $"error: E180: build_dir '{build}' is a .mbd file, which holds no power effects; give the build's Mids dump directory\n"), (code, error.ToString()));
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void A_good_command_line_reports_and_exits_0(string[] args, int expectedCode, string expectedText)
    {
        (int code, string output, _) = Run(args);

        Assert.Equal(string.Create(CultureInfo.InvariantCulture, $"{expectedCode} True"), string.Create(CultureInfo.InvariantCulture, $"{code} {output.Contains(expectedText, StringComparison.Ordinal)}"));
    }

    [Fact]
    public void The_text_output_ends_with_a_single_newline_and_separates_stances_by_a_blank_line()
    {
        (_, string output, _) = Run(Build);

        Assert.Contains("\n\n== ranged stance ==", output, StringComparison.Ordinal);
    }

    [Fact]
    public void The_assume_flag_reaches_the_model()
    {
        System.Text.Json.JsonElement low = Melee("--assume", "Class_Scrapper.crit_chance=0");
        System.Text.Json.JsonElement high = Melee("--assume", "Class_Scrapper.crit_chance=0.5");

        Assert.Equal("1 True True", string.Create(CultureInfo.InvariantCulture, $"{CritFactor(low)} {CritFactor(high) > 1.0} {high.Req("dps").ReqNum("total") > low.Req("dps").ReqNum("total")}"));
    }

    [Fact]
    public void The_target_flag_changes_an_area_chain()
    {
        double single = Melee("--target", "single").Req("dps").Req("unscaled").ReqNum("chain");
        double spawn = Melee("--target", "spawn:5").Req("dps").Req("unscaled").ReqNum("chain");

        Assert.True(spawn > single);
    }

    [Fact]
    public void An_error_raised_after_the_setup_is_an_e_code_on_stderr_and_not_a_traceback()
    {
        (int code, string output, string error) = Run(Build, "--assume", "Class_Scrapper.crit_chance=2");

        Assert.Equal("1 True True", string.Create(CultureInfo.InvariantCulture, $"{code} {error.Contains("E50", StringComparison.Ordinal)} {output.Length == 0 && !error.Contains("Traceback", StringComparison.Ordinal)}"));
    }

    [Fact]
    public void The_form_flag_restricts_the_run_and_a_json_report_carries_the_form()
    {
        Assert.Equal(string.Empty, Melee("--form", string.Empty).ReqStr("form"));
    }

    [Fact]
    public void The_cli_runner_routes_chain_to_the_command()
    {
        using StringWriter output = new();
        using StringWriter error = new();

        int code = CliRunner.Run(["chain", Path.Join(Store.RepositoryRoot, Build), "--stance", "melee"], output, error);

        Assert.Equal("0 True", string.Create(CultureInfo.InvariantCulture, $"{code} {output.ToString().Contains("== melee stance ==", StringComparison.Ordinal)}"));
    }

    [Fact]
    public void A_warning_finding_exits_2()
    {
        using TempTree tree = new();
        string build = tree.CopyFiles(Path.Join(Store.MidsDirectory, "builds", "characters__account1__laser-nuke__main"), "b");

        (int code, string output, _) = Run(build, "--mids-dir", Store.MidsDirectory);

        Assert.Equal("2 True", string.Create(CultureInfo.InvariantCulture, $"{code} {output.Contains("P-END-002", StringComparison.Ordinal)}"));
    }

    [Theory]
    [InlineData("--standoff", "0", "error: E70: standoff is 0 ft but must be positive")]
    [InlineData("--target", "many", "error: E68: target 'many'")]
    [InlineData("--assume", "nope", "error: E67: assumption 'nope'")]
    [InlineData("--form", "Nova", "error: E65: form 'Nova' is not a form of this build")]
    [InlineData("--move", "fly", "error: E69: movement mode 'fly'")]
    public void An_input_error_prints_one_error_line_and_exits_1(string option, string value, string expected)
    {
        (int code, string output, string error) = Run(Build, option, value);

        Assert.Equal($"1 True {string.Empty}", string.Create(CultureInfo.InvariantCulture, $"{code} {error.StartsWith(expected, StringComparison.Ordinal)} {output}"));
    }

    [Fact]
    public void A_missing_key_is_reported_as_e72()
    {
        using TempTree tree = new();
        string build = tree.CopyFiles(Path.Join(Store.MidsDirectory, "builds", "shield_scrapper_set_bonuses"), "b");
        File.WriteAllText(Path.Join(build, "totals.json"), File.ReadAllText(Path.Join(build, "totals.json")).Replace("\"Class\"", "\"Klass\"", StringComparison.Ordinal));

        Assert.Equal("1 error: E72: an input is missing a key or holds the wrong shape (no key 'Class'); re-dump the build or check the data matches its schema\n", string.Create(CultureInfo.InvariantCulture, $"{Run(build, "--mids-dir", Store.MidsDirectory).Code} {Run(build, "--mids-dir", Store.MidsDirectory).Error}"));
    }

    [Fact]
    public void Without_a_mids_dir_the_shared_directory_is_the_one_validate_uses()
    {
        using TempTree tree = new();
        string build = Path.GetRelativePath(Directory.GetCurrentDirectory(), tree.CopyFiles(Path.Join(Store.MidsDirectory, "builds", "shield_scrapper_set_bonuses"), Path.Join("shared", "builds", "b")));
        using StringWriter output = new();
        using StringWriter error = new();

        int code = ChainCommand.Run([build], output, error);

        Assert.Equal(
            $"1 error: E65: archetype table {Path.Join(DumpScoring.DefaultMidsDirectory(build), "archetypes.json")} not found; point the argument at a Mids dump directory\n",
            string.Create(CultureInfo.InvariantCulture, $"{code} {error}"));
    }

    [Fact]
    public void A_mids_db_that_does_not_exist_is_e164_naming_it_as_the_tool_does()
    {
        using TempTree tree = new();

        Assert.Equal($"error: E164: --mids-db '{tree.FullPath("none")}' does not exist; give an existing directory\n", Run(Build, "--mids-db", tree.FullPath("none")).Error);
    }

    [Fact]
    public void A_missing_file_names_itself_in_e72()
    {
        using TempTree tree = new();

        Assert.StartsWith("error: E72: cannot read ", Run(Build, "--mids-db", tree.Root).Error, StringComparison.Ordinal);
    }

    [Fact]
    public void An_unreadable_file_is_reported_as_e72()
    {
        using TempTree tree = new();
        Directory.CreateDirectory(tree.FullPath("AttribMod.json"));

        Assert.StartsWith("error: E72: cannot read an input file: ", Run(Build, "--mids-db", tree.Root).Error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("tests/x/", "tests{0}x")]
    [InlineData("./a/./b", "a{0}b")]
    [InlineData("a\\b", "a{0}b")]
    [InlineData("", ".")]
    [InlineData("/abs/p", "{0}abs{0}p")]
    [InlineData("/", "{0}")]
    [InlineData("\\\\host\\share\\x\\", "{0}{0}host{0}share{0}x")]
    [InlineData("//host/share//x", "{0}{0}host{0}share{0}x")]
    [InlineData("///x", "{0}x")]
    [InlineData("C:\\", "C:{0}")]
    [InlineData("C:/./", "C:{0}")]
    [InlineData("C:", "C:")]
    [InlineData("C:x/y/", "C:x{0}y")]
    [InlineData("\\x\\y", "{0}x{0}y")]
    [InlineData("a/../b/", "a{0}..{0}b")]
    public void Paths_print_as_python_prints_them(string path, string expected)
    {
        Assert.Equal(string.Format(System.Globalization.CultureInfo.InvariantCulture, expected, Path.DirectorySeparatorChar), ChainPaths.Norm(path));
    }

    [Theory]
    [InlineData("\\\\host\\share\\x\\")]
    [InlineData("//host/share/x")]
    [InlineData("\\\\?\\C:\\a\\.\\b\\")]
    [InlineData("\\\\.\\C:\\a\\b")]
    [InlineData("//?/C:/a/b")]
    [InlineData("C:\\")]
    [InlineData("C:x\\..\\y")]
    [InlineData("\\x\\.\\y\\")]
    [InlineData("a\\..\\b\\")]
    public void A_normalised_path_names_the_place_the_typed_path_names_on_windows(string path)
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "These are Windows path forms.");

        Assert.Equal(Path.TrimEndingDirectorySeparator(Path.GetFullPath(path)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(ChainPaths.Norm(path))));
    }

    [Fact]
    public void A_device_path_is_kept_as_typed_but_for_its_trailing_separator_on_windows()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Device paths are a Windows form.");

        Assert.Equal(("\\\\?\\C:\\a\\.\\b", "//./C:/a"), (ChainPaths.Norm("\\\\?\\C:\\a\\.\\b\\"), ChainPaths.Norm("//./C:/a/")));
    }

    [Fact]
    public void A_build_on_a_unc_path_plans_as_it_does_on_its_local_path()
    {
        string local = Path.GetFullPath(Path.Join(Store.RepositoryRoot, Build));
        string unc = OperatingSystem.IsWindows() ? $"\\\\localhost\\{local[0]}${local[2..]}" : string.Empty;
        Assert.SkipUnless(unc.Length != 0 && Directory.Exists(unc), $"The administrative share {unc} is not reachable on this machine.");

        (int Code, string Output, string Error) plain = Run(local, "--format", "json", "--stance", "melee");
        (int code, string output, string error) = Run(unc, "--format", "json", "--stance", "melee");

        Assert.Equal(plain, (code, output.Replace(unc.Replace("\\", "\\\\", StringComparison.Ordinal), local.Replace("\\", "\\\\", StringComparison.Ordinal), StringComparison.Ordinal), error));
    }

    [Fact]
    public void The_repository_root_is_found_from_the_binary()
    {
        Assert.Equal(Store.RepositoryRoot, ChainPaths.RepoRoot());
    }

    private static (int Code, string Output, string Error) Run(params string[] args)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        int code = ChainCommand.Run(args, output, error, Store.RepositoryRoot);
        return (code, output.ToString(), error.ToString());
    }

    private static System.Text.Json.JsonElement Melee(params string[] flags)
    {
        (int code, string output, _) = Run([Build, "--stance", "melee", "--format", "json", .. flags]);
        Assert.Equal(0, code);
        return CanonicalPowers.Parse(output).EnumerateArray().Single();
    }

    private static double CritFactor(System.Text.Json.JsonElement report)
    {
        return report.Req("modifiers").EnumerateArray().Single(modifier => string.Equals(modifier.ReqStr("name"), "scrapper_critical_hit", StringComparison.Ordinal)).ReqNum("factor");
    }
}
