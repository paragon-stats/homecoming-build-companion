using System.Text.Json;
using System.Text.Json.Nodes;

using CohEngine.Core;
using CohEngine.Core.BuildFile;
using CohEngine.Core.Diagnostics;
using CohEngine.Core.Registry;
using CohEngine.TestSupport;

namespace CohEngine.Cli.Tests;

/// <summary><c>validate</c> on a bare <c>.mbd</c> through <see cref="MbdBuildSource"/>, the Python engine's <c>run_validate_mbd</c>.</summary>
public sealed class MbdValidateTests : IDisposable
{
    private static readonly CliCapture Capture = new(FixtureStore.Locate(AppContext.BaseDirectory));
    private static readonly string Bane = BuildFileFixtures.Sample("reference/arachnos-soldier/bane-mace/bane-leviathan.mbd");
    private static readonly string Tanker = Path.Join(Capture.Store.MidsDirectory, "builds", "wpss_tanker_leadership");
    private static readonly MbdBuildSource Source = new();
    private static readonly string SharedDumps = FixtureStore.Locate(AppContext.BaseDirectory).MidsDirectory;

    private readonly string scratch = Directory.CreateTempSubdirectory("coh-mbd-validate").FullName;

    public static TheoryData<string> Builds()
    {
        return [.. Capture.Names("validate-mbd")];
    }

    public static TheoryData<string> SharedFiles()
    {
        return [.. BuildPaths.MbdSharedFiles];
    }

    public static TheoryData<string> CuratedSamples()
    {
        return [.. BuildFileFixtures.CuratedMbd()];
    }

    public void Dispose()
    {
        Directory.Delete(scratch, recursive: true);
    }

    [Theory]
    [MemberData(nameof(Builds))]
    public void Validate_text_matches_the_python_output(string name)
    {
        Assert.Equal((Capture.Output("validate-mbd", name, "txt"), Capture.ExitCode("validate-mbd", name)), Validate(CliCapture.MbdPath(name), "--format", "text"));
    }

    [Theory]
    [MemberData(nameof(Builds))]
    public void Validate_json_matches_the_python_output(string name)
    {
        Assert.Equal((Capture.Output("validate-mbd", name, "json"), Capture.ExitCode("validate-mbd", name)), Validate(CliCapture.MbdPath(name), "--format", "json"));
    }

    [Fact]
    public void Every_capture_has_a_build_file()
    {
        Assert.All(Capture.Names("validate-mbd"), name => Assert.True(File.Exists(CliCapture.MbdPath(name))));
    }

    [Fact]
    public void A_file_with_its_level_1_picks_swapped_fails_validate_naming_both_powers()
    {
        string swapped = BuildFileFixtures.SwappedLevelOneCopy("reference/arachnos-soldier/bane-melee/4-star.mbd", scratch);

        (string output, int code) = Validate(swapped);

        Assert.Equal(1, code);
        Assert.Contains("error: H-POWER-006: 'Training_Gadgets.Bane_Spider_Training.Bane_Spider_Armor', the secondary pick, comes before 'Arachnos_Soldiers.Bane_Spider_Soldier.BS_Bash'", output, StringComparison.Ordinal);
    }

    [Fact]
    public void A_bare_mbd_validates_without_a_harness_dump()
    {
        (string json, int jsonCode) = Validate(Bane, "--format", "json");
        (_, int textCode) = Validate(Bane);

        Assert.Equal((true, true, true), (jsonCode is 0 or 2, textCode is 0 or 2, Rules(json).TrueForAll(rule => !string.Equals(rule.Severity, "error", StringComparison.Ordinal))));
    }

    [Fact]
    public void Seven_powersets_are_reported()
    {
        string path = Mutated(document => document["PowerSets"]!.AsArray().RemoveAt(7));

        Assert.Contains("H-FMT-001", Ids(Validate(path, "--format", "json").Output));
    }

    [Fact]
    public void An_io_level_above_its_set_is_reported()
    {
        MbdDb database = BuildFileFixtures.Database;
        string path = Mutated(document =>
        {
            JsonObject enhancement = document["PowerEntries"]!.AsArray()
                .SelectMany(entry => entry!["SlotEntries"]!.AsArray())
                .Select(slot => slot!["Enhancement"])
                .OfType<JsonObject>()
                .First(candidate => Mbd.IoLevelBounds(candidate["Uid"]!.GetValue<string>(), database) is { Max: < 49 });
            enhancement["IoLevel"] = 50;
        });

        Assert.Contains("H-FMT-002", Ids(Validate(path, "--format", "json").Output));
    }

    // Each message and exit code is the Python engine's output for the same file, captured once at commit 1adeb627.
    [Theory]
    [InlineData("\"50\"", "'50'", 1)]
    [InlineData("5", "5", 1)]
    [InlineData("-1", "-1", 1)]
    [InlineData("5.5", "5.5", 1)]
    [InlineData("1e30", "1e+30", 1)]
    [InlineData("12345678901234567890", "12345678901234567890", 1)]
    [InlineData("true", "True", 1)]
    [InlineData("false", "False", 1)]
    public void A_header_level_is_judged_as_written(string token, string shown, int exitCode)
    {
        string path = WithLevel(token);

        (string output, int code) = Validate(path, "--format", "json");

        Assert.Equal((exitCode, $"the header Level {shown} is not a string of an integer from 0 to 49"), (code, Rules(output).Single(rule => string.Equals(rule.Id, "H-FMT-003", StringComparison.Ordinal)).Message));
    }

    [Fact]
    public void A_string_level_in_range_is_not_reported()
    {
        Assert.DoesNotContain("H-FMT-003", Ids(Validate(WithLevel("\"5\""), "--format", "json").Output));
    }

    [Theory]
    [InlineData("null")]
    [InlineData("\"abc\"")]
    [InlineData("\"5.5\"")]
    public void A_level_that_is_not_an_integer_is_e118(string token)
    {
        Assert.Equal((1, true), RunErrorStartsWith(WithLevel(token), "error: E118: "));
    }

    [Fact]
    public void A_missing_level_key_is_e118()
    {
        string path = Mutated(document => document.AsObject().Remove("Level"));

        Assert.Equal((1, true), RunErrorStartsWith(path, "error: E118: "));
    }

    [Fact]
    public void A_missing_built_with_block_is_e118()
    {
        string path = Mutated(document => document.AsObject().Remove("BuiltWith"));

        Assert.Equal((1, true), RunErrorStartsWith(path, "error: E118: "));
    }

    [Fact]
    public void Without_the_flag_a_grandparent_without_dumps_is_e72_naming_the_directory_and_the_flag()
    {
        string build = Path.Join(Directory.CreateDirectory(Path.Join(scratch, "a", "b")).FullName, "x.mbd");
        File.Copy(Bane, build);

        using StringWriter output = new();
        using StringWriter error = new() { NewLine = "\r\n" };
        int code = CliRunner.Run(["validate", build], output, error, Source);

        Assert.Equal((1, $"error: E72: cannot read the default shared dump directory {Path.Join(scratch, "a")}, two levels above {build}, which holds no enhancements.json; pass --mids-dir <dir> with the shared dumps\n"), (code, error.ToString()));
    }

    [Fact]
    public void Without_the_flag_a_grandparent_with_a_stray_powers_file_is_e72_naming_the_first_missing_file()
    {
        using TempTree tree = new();
        tree.Write("a/powers.json", "[]");
        string build = Path.Join(Directory.CreateDirectory(tree.FullPath("a/b")).FullName, "x.mbd");
        File.Copy(Bane, build);

        (int code, string text) = Refused("validate", build);

        Assert.Equal((1, $"error: E72: cannot read the default shared dump directory {tree.FullPath("a")}, two levels above {build}, which holds no enhancements.json; pass --mids-dir <dir> with the shared dumps\n"), (code, text));
    }

    [Fact]
    public void Without_the_flag_a_dump_directory_whose_default_holds_no_dumps_is_e72_naming_it_and_the_flag()
    {
        using TempTree tree = new();
        string build = tree.CopyFiles(Path.Join(SharedDumps, "builds", "shield_scrapper_set_bonuses"), "a/b/c");

        (int code, string text) = Refused("validate", build);

        Assert.Equal((1, $"error: E72: cannot read the default shared dump directory {tree.FullPath("a")}, two levels above {build}, which holds no enhancements.json; pass --mids-dir <dir> with the shared dumps\n"), (code, text));
    }

    [Fact]
    public void The_flag_beats_an_empty_default_for_a_dump_directory()
    {
        using TempTree tree = new();
        string build = tree.CopyFiles(Path.Join(SharedDumps, "builds", "shield_scrapper_set_bonuses"), "a/b/c");
        using StringWriter output = new();
        using StringWriter error = new();

        int code = CliRunner.Run(["validate", build, "--mids-dir", SharedDumps], output, error, Source);

        Assert.Equal((1, string.Empty), (code, error.ToString()));
    }

    [Fact]
    public void A_shared_directory_holding_only_the_listed_files_validates_a_mbd_as_the_full_one_does()
    {
        using TempTree tree = new();
        string shared = Directory.CreateDirectory(tree.FullPath("shared")).FullName;
        foreach (string file in BuildPaths.MbdSharedFiles)
        {
            File.Copy(Path.Join(Capture.Store.MidsDirectory, file), Path.Join(shared, file));
        }

        string build = Path.Join(Directory.CreateDirectory(tree.FullPath("shared/builds")).FullName, "x.mbd");
        File.Copy(Bane, build);

        Assert.Equal(Validate(Bane), CliCapture.Run(Source, "validate", build));
    }

    [Theory]
    [MemberData(nameof(SharedFiles))]
    public void Each_listed_file_is_read_by_mbd_validation(string file)
    {
        using TempTree tree = new();
        string shared = tree.CopyFiles(Capture.Store.MidsDirectory, "shared");
        File.Delete(Path.Join(shared, file));

        (int code, string text) = Refused("validate", Bane, "--mids-dir", shared);

        Assert.Equal((1, true), (code, text.StartsWith("error: E72: cannot read ", StringComparison.Ordinal) && text.Contains(file, StringComparison.Ordinal)));
    }

    [Fact]
    public void A_directory_named_like_a_mbd_is_e164_saying_it_is_a_directory()
    {
        string build = Directory.CreateDirectory(Path.Join(scratch, "x.mbd")).FullName;

        (int code, string text) = Refused("validate", build, "--mids-dir", Capture.Store.MidsDirectory);

        Assert.Equal((1, $"error: E164: build_dir '{build}' is a directory, not a file; give the file itself\n"), (code, text));
    }

    [Fact]
    public void A_power_the_database_lacks_is_e77()
    {
        string path = Mutated(document => document["PowerEntries"]![0]!["PowerName"] = "Nope.Nope.Nope");

        (int code, string error) = RunError(path);

        Assert.Equal((1, true), (code, error.StartsWith("error: E77: ", StringComparison.Ordinal)));
    }

    [Fact]
    public void An_enhancement_the_database_lacks_is_e78()
    {
        (int code, string error) = RunError(BuildFileFixtures.Sample("community/dominator/general/unknown-arsenal-arsenal.mbd"));

        Assert.Equal((1, true), (code, error.StartsWith("error: E78: Dominator_Control.Arsenal_Control.Cryo_Freeze_Ray slot at level 1 holds Gladiator's Javelin: Chance of Damage(Toxic), which enhancements.json lacks;", StringComparison.Ordinal)));
    }

    [Fact]
    public void An_unreadable_mbd_is_e118()
    {
        string path = Path.Join(scratch, "broken.mbd");
        File.WriteAllText(path, "{ not json");

        (int code, string error) = RunError(path);

        Assert.Equal((1, true), (code, error.StartsWith("error: E118: ", StringComparison.Ordinal)));
    }

    [Fact]
    public void Without_the_flag_the_shared_directory_is_two_levels_above_the_mbd_as_for_a_dump()
    {
        using TempTree tree = new();
        tree.CopyFiles(Capture.Store.MidsDirectory, "shared");
        string build = Path.Join(Directory.CreateDirectory(tree.FullPath("shared/builds")).FullName, "x.mbd");
        File.Copy(Bane, build);

        Assert.Equal(Validate(Bane), CliCapture.Run(Source, "validate", build));
    }

    [Fact]
    public void The_mids_directory_flag_beats_the_derived_default_when_both_exist_and_differ()
    {
        using TempTree tree = new();
        tree.CopyFiles(Capture.Store.MidsDirectory, "shared");
        tree.Write("shared/powers.json", "[]");
        string build = Path.Join(Directory.CreateDirectory(tree.FullPath("shared/builds")).FullName, "x.mbd");
        File.Copy(Bane, build);

        (string defaultOutput, int defaultCode) = CliCapture.Run(Source, "validate", build);

        Assert.Equal(Validate(Bane), CliCapture.Run(Source, "validate", build, "--mids-dir", Capture.Store.MidsDirectory));
        Assert.NotEqual(Validate(Bane), (defaultOutput, defaultCode));
    }

    [Fact]
    public void Without_the_flag_a_sample_build_outside_a_dump_tree_is_refused()
    {
        (_, int code) = CliCapture.Run(Source, "validate", Bane);

        Assert.Equal(1, code);
    }

    [Theory]
    [MemberData(nameof(CuratedSamples))]
    public void A_curated_sample_holds_no_error_finding(string path)
    {
        IReadOnlyList<Diagnostic> diagnostics = ValidateCommand.RunMbd(Source, path, Capture.Store.MidsDirectory);

        Assert.DoesNotContain(diagnostics, diagnostic => string.Equals(diagnostic.Severity, "error", StringComparison.Ordinal));
    }

    [Fact]
    public void The_loaded_tanker_build_validates_without_errors()
    {
        IReadOnlyList<Diagnostic> diagnostics = ValidateCommand.RunDump(Tanker, Capture.Store.MidsDirectory);

        Assert.DoesNotContain(diagnostics, diagnostic => string.Equals(diagnostic.Severity, "error", StringComparison.Ordinal));
    }

    private static List<(string Id, string Severity, string Message)> Rules(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return [.. document.RootElement.EnumerateArray().Select(item => (item.GetProperty("rule_id").GetString()!, item.GetProperty("severity").GetString()!, item.GetProperty("message").GetString()!))];
    }

    private static (int Code, bool Matches) RunErrorStartsWith(string path, string prefix)
    {
        (int code, string error) = RunError(path);
        return (code, error.StartsWith(prefix, StringComparison.Ordinal));
    }

    private static HashSet<string> Ids(string json)
    {
        return new(Rules(json).Select(rule => rule.Id), StringComparer.Ordinal);
    }

    private static (string Output, int ExitCode) Validate(params string[] args)
    {
        return CliCapture.Run(Source, ["validate", .. args, "--mids-dir", Capture.Store.MidsDirectory]);
    }

    private static (int Code, string Error) Refused(params string[] args)
    {
        using StringWriter output = new();
        using StringWriter error = new() { NewLine = "\r\n" };
        int code = CliRunner.Run(args, output, error, Source);
        return (code, error.ToString());
    }

    private static (int Code, string Error) RunError(string path)
    {
        using StringWriter output = new();
        using StringWriter error = new() { NewLine = "\r\n" };
        int code = CliRunner.Run(["validate", path, "--mids-dir", Capture.Store.MidsDirectory], output, error, Source);
        return (code, error.ToString());
    }

    private string Mutated(Action<JsonNode> mutate)
    {
        JsonNode document = JsonNode.Parse(File.ReadAllText(Bane))!;
        mutate(document);
        string path = Path.Join(scratch, "mutated.mbd");
        File.WriteAllText(path, document.ToJsonString());
        return path;
    }

    // The token is written as given, so a number keeps the form the file holds.
    private string WithLevel(string token)
    {
        string path = Mutated(document => document["Level"] = "@@");
        File.WriteAllText(path, File.ReadAllText(path).Replace("\"@@\"", token, StringComparison.Ordinal));
        return path;
    }
}
