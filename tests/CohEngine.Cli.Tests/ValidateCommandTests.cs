using System.Text.Json;

using CohEngine.Core;
using CohEngine.Core.BuildFile;
using CohEngine.Core.Data;
using CohEngine.Core.Diagnostics;
using CohEngine.Core.Registry;
using CohEngine.TestSupport;

namespace CohEngine.Cli.Tests;

public sealed class ValidateCommandTests
{
    private const string Build = "shield_scrapper_set_bonuses";

    private const string ValidateUsage = "usage: coh-engine validate <build> [--mids-dir DIR] [--format text|json] [--slotting] [--expect NAME=VALUE]... (a claim holds when the number, rounded half away from zero to the claim's own decimal places, equals it)";

    private static readonly FixtureStore Store = FixtureStore.Locate(AppContext.BaseDirectory);

    private static readonly string Mbd = BuildFileFixtures.Sample("reference/arachnos-soldier/bane-mace/bane-leviathan.mbd");

    private static string BuildDirectory => Path.Join(Store.MidsDirectory, "builds", Build);

    public static TheoryData<string[], string> BadCommandLines()
    {
        return new()
        {
            { ["validate"], "the following arguments are required: build_dir; give the build directory or .mbd file" },
            { ["validate", "a", "b"], "unrecognized arguments: b; remove it, or use one of --mids-dir, --format, --slotting, --expect" },
            { ["validate", "a", "--bogus"], "unrecognized arguments: --bogus; remove it, or use one of --mids-dir, --format, --slotting, --expect" },
            { ["validate", "a", "--format"], "argument --format: expected one argument; give a value after --format" },
            { ["validate", "a", "--mids-dir"], "argument --mids-dir: expected one argument; give a value after --mids-dir" },
            { ["validate", "a", "--format", "xml"], "argument --format: invalid choice: 'xml'; choose one of text, json" },
            { ["validate", "a", "--format=yaml"], "argument --format: invalid choice: 'yaml'; choose one of text, json" },
        };
    }

    [Theory]
    [MemberData(nameof(BadCommandLines))]
    public void A_bad_validate_command_line_is_a_usage_error(string[] args, string problem)
    {
        (int code, string output, string error) = Run(args);

        Assert.Equal((2, string.Empty, $"{ValidateUsage}\ncoh-engine validate: error: E230: {problem}\n"), (code, output, error));
    }

    [Theory]
    [InlineData("--help")]
    [InlineData("-h")]
    public void Help_after_validate_prints_its_usage_and_exits_0(string flag)
    {
        Assert.Equal((0, ValidateUsage + "\n", string.Empty), Run("validate", flag));
    }

    [Fact]
    public void Equals_forms_of_the_options_are_accepted()
    {
        (int code, string output, _) = Run("validate", $"--mids-dir={Store.MidsDirectory}", "--format=json", BuildDirectory);

        Assert.Equal((1, true), (code, output.StartsWith("[\n  {", StringComparison.Ordinal)));
    }

    [Fact]
    public void A_trailing_separator_on_the_build_directory_still_finds_the_shared_dumps()
    {
        Assert.Equal(1, Run("validate", BuildDirectory + Path.DirectorySeparatorChar).Code);
    }

    [Fact]
    public void Missing_dump_files_are_e72_naming_the_file()
    {
        string empty = Path.Join(Path.GetTempPath(), "coh-empty-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(empty);
        try
        {
            (int code, string output, string error) = Run("validate", empty, "--mids-dir", Store.MidsDirectory);

            Assert.Equal((1, string.Empty, true), (code, output, error.StartsWith("error: E72: cannot read ", StringComparison.Ordinal) && error.Contains("powers_effects.json: No such file or directory; check that the path exists and is readable", StringComparison.Ordinal)));
        }
        finally
        {
            Directory.Delete(empty);
        }
    }

    [Fact]
    public void A_missing_directory_is_e72_with_the_systems_reason_which_names_the_path()
    {
        Assert.Equal("error: E72: cannot read an input file: Could not find a part of the path 'C:\\x'; check that the path exists and is readable\n", RunThrowing(new DirectoryNotFoundException("Could not find a part of the path 'C:\\x'.")).Error);
    }

    [Fact]
    public void A_missing_file_names_itself()
    {
        Assert.Equal("error: E72: cannot read slots.json: No such file or directory; check that the path exists and is readable\n", RunThrowing(new FileNotFoundException("gone", "slots.json")).Error);
    }

    [Fact]
    public void Another_io_failure_prints_its_own_reason()
    {
        Assert.Equal("error: E72: cannot read an input file: disk on fire; check that the path exists and is readable\n", RunThrowing(new IOException("disk on fire")).Error);
    }

    [Fact]
    public void A_denied_read_is_e72()
    {
        Assert.Equal((1, true), (RunThrowing(new UnauthorizedAccessException("denied")).Code, RunThrowing(new UnauthorizedAccessException("denied")).Error.Contains("denied", StringComparison.Ordinal)));
    }

    [Fact]
    public void An_engine_exception_prints_its_message_as_is()
    {
        Assert.Equal((1, "error: E99: rejected input\n"), RunThrowing(new EngineException("E99: rejected input")) is (var code, _, var error) ? (code, error) : default);
    }

    [Fact]
    public void An_argument_exception_loses_its_parameter_suffix()
    {
        Assert.Equal("error: E09: unknown archetype class name: 'Class_X'\n", RunThrowing(NamedArgument("Class_X")).Error);
    }

    [Fact]
    public void An_argument_exception_without_a_parameter_prints_whole()
    {
        Assert.Equal("error: E11: nothing\n", RunThrowing(new NamelessArgumentException("E11: nothing")).Error);
    }

    [Fact]
    public void An_invalid_data_exception_prints_its_message()
    {
        Assert.Equal("error: H-ENH-001: x\n", RunThrowing(new InvalidDataException("H-ENH-001: x")).Error);
    }

    [Theory]
    [InlineData(typeof(KeyNotFoundException))]
    [InlineData(typeof(JsonException))]
    public void A_dump_of_the_wrong_shape_is_e72(Type exceptionType)
    {
        Exception exception = (Exception)Activator.CreateInstance(exceptionType, "missing 'Class'")!;

        Assert.Equal(
            "error: E72: an input is missing a key or holds the wrong shape (missing 'Class'); re-dump the build or check the data matches its schema\n",
            RunThrowing(exception).Error);
    }

    [Fact]
    public void A_coded_unsupported_feature_is_one_line_and_exit_1_and_an_uncoded_one_is_not_an_input_error()
    {
        Assert.Equal((1, string.Empty, "error: E15: DPS for X requires a later port\n"), RunThrowing(new NotSupportedException("E15: DPS for X requires a later port")));
        Assert.Throws<NotSupportedException>(() => RunThrowing(new NotSupportedException("A .mbd file is written by Mbd.Serialize, not by this converter.")));
    }

    [Fact]
    public void A_mbd_without_a_source_is_unavailable()
    {
        (int code, string output, string error) = Run("validate", Mbd);

        Assert.Equal((1, string.Empty, $"error: E72: cannot read {Mbd}: .mbd validation is not available in this build; validate a Mids dump directory instead\n"), (code, output, error));
    }

    [Fact]
    public void A_mbd_path_is_known_by_its_extension_in_any_letter_case()
    {
        using TempTree tree = new();
        string upper = Path.Join(tree.Root, "BUILD.MBD");
        File.Copy(Mbd, upper);

        (int code, string output, string error) = Run("validate", upper);

        Assert.Equal((1, string.Empty, $"error: E72: cannot read {upper}: .mbd validation is not available in this build; validate a Mids dump directory instead\n"), (code, output, error));
    }

    [Theory]
    [InlineData("no-such-build")]
    [InlineData("no-such-build.mbd")]
    public void A_build_that_does_not_exist_is_e164_naming_it(string build)
    {
        string kind = build.EndsWith(".mbd", StringComparison.Ordinal) ? "file" : "directory";

        Assert.Equal((1, string.Empty, $"error: E164: build_dir '{build}' does not exist; give an existing {kind}\n"), Run("validate", build));
    }

    [Fact]
    public void A_shared_directory_that_does_not_exist_is_e164_naming_it()
    {
        Assert.Equal((1, string.Empty, "error: E164: --mids-dir 'no-such-mids' does not exist; give an existing directory\n"), Run("validate", BuildDirectory, "--mids-dir", "no-such-mids"));
    }

    [Fact]
    public void A_mbd_goes_through_the_source_with_the_format_rules_armed()
    {
        BuildFixture fixture = Store.Build(Build);
        MbdFormat format = new(["a", "b"], "50", new Dictionary<int, (int Min, int Max)>());
        FixedSource source = new(new MbdValidationInput(fixture.Powers, fixture.Slots.ToDictionary(entry => entry.BuildIndex, entry => entry.Slots), format));

        (int code, string output, _) = Run(source, "validate", Mbd, "--format", "json", "--mids-dir", Store.MidsDirectory);

        Assert.Equal((1, true, true), (code, output.Contains("H-FMT-001", StringComparison.Ordinal), output.Contains("H-FMT-003", StringComparison.Ordinal)));
    }

    [Fact]
    public void A_mbd_uses_the_given_mids_directory()
    {
        FixedSource source = new(new MbdValidationInput([], new Dictionary<int, IReadOnlyList<SlotRef>>(), new MbdFormat(new string[8], "49", new Dictionary<int, (int Min, int Max)>())));

        Assert.Equal((0, "no violations\n"), Run(source, "validate", Mbd, "--mids-dir", Store.MidsDirectory) is (var code, var output, _) ? (code, output) : default);
    }

    [Fact]
    public void The_pure_proc_exemption_is_armed_through_the_effects_dump()
    {
        BuildFixture fixture = Store.Build(Build);
        Dictionary<int, IReadOnlyList<SlotRef>> slots = fixture.Slots.ToDictionary(entry => entry.BuildIndex, entry => entry.Slots);
        IReadOnlyDictionary<int, EnhancementLegality> enhancements = EnhancementLegality.Load(Path.Join(Store.MidsDirectory, "enhancements.json"));

        int armed = LegalityRunner.Check(fixture.Powers, slots, enhancements, Store.SetBonuses, Store.EnhancementEffects).Count(IsLoneSetPiece);
        int bare = LegalityRunner.Check(fixture.Powers, slots, enhancements, Store.SetBonuses).Count(IsLoneSetPiece);
        int viaCommand = ValidateCommand.RunDump(BuildDirectory, Store.MidsDirectory).Count(IsLoneSetPiece);

        Assert.Equal((armed, true), (viaCommand, bare >= armed));
    }

    [Fact]
    public void An_empty_command_line_prints_the_status_banner()
    {
        (int code, string output, _) = Run();

        Assert.Equal((0, "coh-engine: the build engine for City of Heroes: Homecoming, with the build math of MidsReborn.\nCommands: rules, validate, chain, score, extract-canonical, patch-notes, source-manifest, mcp, ask. Run coh-engine --help for the usage.\n"), (code, output));
    }

    [Fact]
    public void The_command_refuses_null_arguments()
    {
        Assert.Throws<ArgumentNullException>(() => ValidateCommand.RunDump(null!, Store.MidsDirectory));
        Assert.Throws<ArgumentNullException>(() => ValidateCommand.RunDump(BuildDirectory, null!));
        Assert.Throws<ArgumentNullException>(() => ValidateCommand.RunMbd(null!, "x.mbd", Store.MidsDirectory));
    }

    [Fact]
    public void Validate_slotting_reports_the_widow_build()
    {
        string build = Path.Join(Store.MidsDirectory, "builds", "community__arachnos-widow__general__unknown-melee");

        (int code, string output, _) = Run("validate", build, "--slotting");

        string[] lines = Lines(output);
        Assert.Equal(2, code);
        Assert.Single(lines, line => line.Contains("warning: P-ED-002:", StringComparison.Ordinal) && line.Contains("'Pool.Speed.Hasten' slot 3", StringComparison.Ordinal));
        Assert.Single(lines, line => line.Contains("warning: P-POWER-001:", StringComparison.Ordinal) && line.Contains("opens at level 22 but is picked at level 41", StringComparison.Ordinal));
        Assert.Single(lines, line => line.Contains("warning: P-SET-002:", StringComparison.Ordinal) && line.Contains("Combat_Training:_Defensive", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_slotting_reports_p_ed_001_on_the_weave_of_arsenal_dominator_incarnate_slotted()
    {
        string build = Path.Join(Store.MidsDirectory, "builds", "arsenal_dominator_incarnate_slotted");

        (_, string output, _) = Run("validate", build, "--slotting");

        Assert.Single(Lines(output), line => line.Contains("warning: P-ED-001:", StringComparison.Ordinal) && line.Contains("Weave' slot 4", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_slotting_reads_an_mbd()
    {
        string mbd = BuildFileFixtures.Sample("community/arachnos-widow/general/unknown-melee.mbd");

        (int code, string output, _) = Run(new MbdBuildSource(), "validate", mbd, "--slotting", "--mids-dir", Store.MidsDirectory);

        Assert.Equal(2, code);
        Assert.Contains("warning: P-POWER-001:", output, StringComparison.Ordinal);
        Assert.Contains("warning: P-ED-002:", output, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_slotting_adds_no_warning_to_the_stalker_build()
    {
        const string name = "community__stalker__general__unknown-fiery-invulnerability";
        CliCapture capture = new(Store);

        (int code, string output, _) = Run("validate", capture.BuildDirectory(name), "--slotting");

        string kept = string.Concat(Lines(output).Where(line => !line.Contains(": info: ", StringComparison.Ordinal)).Select(line => line + "\n"));
        Assert.Equal((capture.Output("validate", name, "txt"), capture.ExitCode("validate", name)), (kept, code));
    }

    private static (int Code, string Output, string Error) Run(IMbdBuildSource? source, params string[] args)
    {
        using StringWriter output = new() { NewLine = "\r\n" };
        using StringWriter error = new() { NewLine = "\r\n" };
        int code = CliRunner.Run(args, output, error, source);
        return (code, output.ToString(), error.ToString());
    }

    private static (int Code, string Output, string Error) Run(params string[] args)
    {
        return Run(source: null, args);
    }

    private static (int Code, string Output, string Error) RunThrowing(Exception exception)
    {
        return Run(new ThrowingSource(exception), "validate", Mbd, "--mids-dir", Store.MidsDirectory);
    }

    private static string[] Lines(string output)
    {
        return [.. output.Split('\n', StringSplitOptions.RemoveEmptyEntries)];
    }

    private static ArgumentException NamedArgument(string path)
    {
        return new ArgumentException($"E09: unknown archetype class name: '{path}'", nameof(path));
    }

    private static bool IsLoneSetPiece(Diagnostic diagnostic)
    {
        return string.Equals(diagnostic.RuleId, "P-SET-001", StringComparison.Ordinal);
    }

    private sealed class ThrowingSource(Exception exception) : IMbdBuildSource
    {
        public MbdValidationInput Load(string path, SharedFileSet sharedFiles)
        {
            throw exception;
        }
    }

    private sealed class FixedSource(MbdValidationInput build) : IMbdBuildSource
    {
        public MbdValidationInput Load(string path, SharedFileSet sharedFiles)
        {
            return build;
        }
    }

    // An argument exception that names no parameter, as some library code throws; the runner reads it through ArgumentException.
    private sealed class NamelessArgumentException(string message) : ArgumentException(message);
}
