using CohEngine.Core.Data;
using CohEngine.Core.Diagnostics;

namespace CohEngine.Mcp.Tests;

public sealed class ErrorTextTests
{
    private const string Slotted = "shield_scrapper_set_bonuses";

    [Fact]
    public async Task A_missing_dump_file_is_reported_by_its_fixed_name_and_no_path()
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);
        string empty = NewDirectory();
        try
        {
            string error = await harness.CallErrorAsync("score", ("buildDir", McpHarness.BuildDir(Slotted)), ("midsDir", empty), ("attribModPath", Path.Join(McpHarness.Store.Root, "attribmod", "AttribMod.json")), ("mathsPath", Path.Join(McpHarness.Store.Root, "Maths.mhd"))).ConfigureAwait(true);

            Assert.Equal(McpHarness.Error(ErrorCodes.E72, expected: "archetypes.json"), error);
            Assert.DoesNotContain(empty, error, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(empty);
        }
    }

    [Fact]
    public async Task A_dump_file_of_the_wrong_shape_is_an_e72_without_any_path()
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);
        string bad = NewDirectory();
        await File.WriteAllTextAsync(Path.Join(bad, "powers_effects.json"), "{}", TestContext.Current.CancellationToken).ConfigureAwait(true);
        try
        {
            string error = await harness.CallErrorAsync("check_hard_limits", ("buildDir", bad)).ConfigureAwait(true);

            Assert.Equal(McpHarness.Error(ErrorCodes.E72), error);
        }
        finally
        {
            File.Delete(Path.Join(bad, "powers_effects.json"));
            Directory.Delete(bad);
        }
    }

    [Fact]
    public async Task A_build_directory_at_the_filesystem_root_has_no_default_shared_directory()
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);
        string root = Path.GetPathRoot(Path.GetTempPath())!;

        string error = await harness.CallErrorAsync("check_legality", ("buildDir", root)).ConfigureAwait(true);

        Assert.Equal(McpHarness.Error(ErrorCodes.E164, "midsDir"), error);
    }

    [Fact]
    public async Task A_shared_directory_at_the_filesystem_root_is_refused_naming_mids_dir()
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);
        string root = Path.GetPathRoot(Path.GetTempPath())!;

        string error = await harness.CallErrorAsync("score", ("buildDir", McpHarness.BuildDir(Slotted)), ("midsDir", root)).ConfigureAwait(true);

        Assert.Equal(McpHarness.Error(ErrorCodes.E164, "midsDir", root), error);
    }

    [Fact]
    public async Task Explicit_data_file_paths_give_the_same_answer_as_the_default_layout()
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);
        string build = McpHarness.BuildDir(Slotted);
        string attribMod = Path.Join(McpHarness.Store.Root, "attribmod", "AttribMod.json");
        string maths = Path.Join(McpHarness.Store.Root, "Maths.mhd");

        string byDefault = (await harness.CallJsonAsync("score", ("buildDir", build)).ConfigureAwait(true)).ToJsonString();
        string explicitPaths = (await harness.CallJsonAsync("score", ("buildDir", build), ("midsDir", McpHarness.Store.MidsDirectory), ("attribModPath", attribMod), ("mathsPath", maths)).ConfigureAwait(true)).ToJsonString();
        string totals = (await harness.CallJsonAsync("totals", ("buildDir", build), ("attribModPath", attribMod), ("mathsPath", maths)).ConfigureAwait(true)).ToJsonString();
        string set = (await harness.CallJsonAsync("set_bonus_lookup", ("setName", "Thunderstrike"), ("buildDir", build), ("attribModPath", attribMod)).ConfigureAwait(true)).ToJsonString();

        Assert.Equal(byDefault, explicitPaths);
        Assert.Contains("defense_percent", totals, StringComparison.Ordinal);
        Assert.Contains("RangedST", set, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("score", "attribModPath")]
    [InlineData("score", "mathsPath")]
    [InlineData("totals", "attribModPath")]
    [InlineData("set_bonus_lookup", "attribModPath")]
    public async Task A_missing_data_file_path_is_a_named_error(string tool, string parameter)
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);
        string missing = Path.Join(McpHarness.Store.Root, "no-such-file");

        (string, object)[] arguments = [("buildDir", McpHarness.BuildDir(Slotted)), (parameter, missing)];

        // Only the set lookup takes setName; any other tool refuses an argument it does not take.
        string error = await harness.CallErrorAsync(tool, string.Equals(tool, "set_bonus_lookup", StringComparison.Ordinal) ? [("setName", "Thunderstrike"), .. arguments] : arguments).ConfigureAwait(true);

        Assert.Equal(McpHarness.Error(ErrorCodes.E164, parameter, missing), error);
    }

    [Fact]
    public void An_enum_without_a_member_for_an_index_is_a_data_shape_error()
    {
        EnumMaps enums = new(new Dictionary<string, IReadOnlyDictionary<string, int>>(StringComparer.Ordinal)
        {
            ["eDamage"] = new Dictionary<string, int>(StringComparer.Ordinal) { ["None"] = 0 },
        });

        EngineException short_ = Assert.Throws<EngineException>(() => EngineTools.Named([0.0, 1.0], enums, "eDamage", percent: false));
        EngineException absent = Assert.Throws<EngineException>(() => EngineTools.Named([0.0], enums, "eMez", percent: true));

        Assert.Equal("E168: the shared enums.json has no eDamage member at index 1; use the enums.json dumped with the build", short_.Message);
        Assert.StartsWith("E168: the shared enums.json has no eMez member at index 0", absent.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_vector_is_named_and_scaled_to_percentages()
    {
        EnumMaps enums = new(new Dictionary<string, IReadOnlyDictionary<string, int>>(StringComparer.Ordinal)
        {
            ["eDamage"] = new Dictionary<string, int>(StringComparer.Ordinal) { ["None"] = 0, ["Fire"] = 1 },
        });

        Dictionary<string, double> named = EngineTools.Named([0.0, 0.125], enums, "eDamage", percent: true);

        Assert.Equal(12.5, named["Fire"], 6);
    }

    private static string NewDirectory()
    {
        string directory = Path.Join(Path.GetTempPath(), "coh-engine-mcp-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
    }
}
