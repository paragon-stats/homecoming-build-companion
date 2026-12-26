using CohEngine.Core;
using CohEngine.Core.Data;
using CohEngine.Core.Registry;
using CohEngine.TestSupport;

namespace CohEngine.Cli.Tests;

public sealed class ValidateExpectTests
{
    private const string Clean = "shield_scrapper_noslots";

    private static readonly FixtureStore Store = FixtureStore.Locate(AppContext.BaseDirectory);

    private static readonly string Mbd = BuildFileFixtures.Sample("reference/arachnos-soldier/bane-mace/bane-leviathan.mbd");

    private static string RangedBuildDirectory => Path.Join(Store.MidsDirectory, "builds", "shield_scrapper_set_bonuses");

    private static string BuildDirectory => Path.Join(Store.MidsDirectory, "builds", Clean);

    [Fact]
    public void A_claim_that_holds_to_its_own_decimal_places_passes()
    {
        double actual = double.Parse(Metric("resist_min"), System.Globalization.CultureInfo.InvariantCulture);
        string claim = Math.Round(actual, 1, MidpointRounding.AwayFromZero).ToString("F1", System.Globalization.CultureInfo.InvariantCulture);

        (int code, string output, string error) = Run("validate", BuildDirectory, "--expect", "resist_min=" + claim);

        Assert.Equal((0, "no violations\n", string.Empty), (code, output, error));
    }

    [Fact]
    public void A_ranged_defense_claim_that_matches_the_reference_dump_passes()
    {
        (_, string output, string error) = Run("validate", RangedBuildDirectory, "--expect", "defense.ranged=34.96");

        Assert.Equal(string.Empty, error);
        Assert.DoesNotContain("P-EXPECT-001", output, StringComparison.Ordinal);
    }

    [Fact]
    public void A_ranged_defense_claim_that_is_wrong_fails_with_expected_and_actual()
    {
        (int code, string output, _) = Run("validate", RangedBuildDirectory, "--expect", "defense.ranged=40.1");

        Assert.Equal(1, code);
        Assert.Contains("E160: defense.ranged is 34.959", output, StringComparison.Ordinal);
        Assert.Contains(", expected 40.1; ", output, StringComparison.Ordinal);
    }

    [Fact]
    public void A_total_path_is_read_without_regard_to_case_and_holds_for_resistance_too()
    {
        double smashing = Store.Build(Clean).Totals.Totals.Res[Store.Enums.Maps["eDamage"]["Smashing"]] * 100.0;
        string claim = Math.Round(smashing, 1, MidpointRounding.AwayFromZero).ToString("F1", System.Globalization.CultureInfo.InvariantCulture);

        (int code, string output, _) = Run("validate", BuildDirectory, "--expect", "Resistance.SMASHING=" + claim);

        Assert.Equal((0, "no violations\n"), (code, output));
    }

    [Fact]
    public void A_flag_claim_that_holds_passes_in_the_equals_form()
    {
        Assert.Equal((0, "no violations\n"), Run("validate", BuildDirectory, "--expect=perma_hasten=false") is (var code, var output, _) ? (code, output) : default);
    }

    [Fact]
    public void A_claim_that_differs_prints_one_diagnostic_and_exits_1()
    {
        (int code, string output, string error) = Run("validate", BuildDirectory, "--expect", "resist_min=99.99");

        string expected = $"{BuildDirectory}:1:1: error: P-EXPECT-001: E160: resist_min is {Metric("resist_min")}, expected 99.99; correct the claim, or change the build until the metric holds the claimed value\n";
        Assert.Equal((1, expected, string.Empty), (code, output, error));
    }

    [Fact]
    public void Each_mismatched_metric_gets_its_own_diagnostic()
    {
        (int code, string output, _) = Run("validate", BuildDirectory, "--expect", "resist_min=99.99", "--expect", "defense_positional_min=88.8", "--expect", "perma_dom=false");

        string[] lines = output.TrimEnd('\n').Split('\n');
        Assert.Equal(1, code);
        Assert.Equal(2, lines.Length);
        Assert.Contains("resist_min is", lines[0], StringComparison.Ordinal);
        Assert.Contains("defense_positional_min is", lines[1], StringComparison.Ordinal);
    }

    [Fact]
    public void A_flag_mismatch_reads_true_or_false()
    {
        (int code, string output, _) = Run("validate", BuildDirectory, "--expect", "perma_hasten=true");

        Assert.Equal(1, code);
        Assert.Contains("E160: perma_hasten is False, expected true; ", output, StringComparison.Ordinal);
    }

    [Fact]
    public void The_json_form_carries_the_expected_and_actual_values()
    {
        (int code, string output, _) = Run("validate", BuildDirectory, "--format", "json", "--expect", "resist_min=99.99");

        Assert.Equal(1, code);
        Assert.Contains("\"rule_id\": \"P-EXPECT-001\"", output, StringComparison.Ordinal);
        Assert.Contains("\"expected\": 99.99", output, StringComparison.Ordinal);
        Assert.Contains("\"actual\": " + Metric("resist_min"), output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("defense.bogus")]
    [InlineData("defense.ranged.extra")]
    [InlineData("recharge.ranged")]
    public void A_total_path_that_names_no_total_is_an_input_error(string name)
    {
        (int code, _, string error) = Run("validate", BuildDirectory, "--expect", name + "=1");

        Assert.Equal(1, code);
        Assert.StartsWith($"error: E161: unknown name '{name}' in --expect; ", error, StringComparison.Ordinal);
    }

    [Fact]
    public void An_unknown_metric_is_an_input_error()
    {
        (int code, string output, string error) = Run("validate", BuildDirectory, "--expect", "bogus=1");

        Assert.Equal((1, string.Empty), (code, output));
        Assert.StartsWith("error: E161: unknown name 'bogus' in --expect; use a metric (defense_positional_min, perma_dom, perma_hasten, resist_min) or defense.<type> or resistance.<type>", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("resist_min=abc", "E162: --expect resist_min=abc is not a number; resist_min is a numeric metric")]
    [InlineData("perma_dom=maybe", "E162: --expect perma_dom=maybe is not true or false; perma_dom is a flag metric")]
    public void A_value_that_does_not_fit_its_metric_is_an_input_error(string claim, string message)
    {
        (int code, _, string error) = Run("validate", BuildDirectory, "--expect", claim);

        Assert.Equal((1, "error: " + message + "\n"), (code, error));
    }

    [Theory]
    [InlineData("resist_min")]
    [InlineData("=1")]
    [InlineData("resist_min=")]
    public void A_claim_without_a_metric_and_a_value_is_a_usage_error(string claim)
    {
        (int code, _, string error) = Run("validate", BuildDirectory, "--expect", claim);

        Assert.Equal(2, code);
        Assert.EndsWith($"coh-engine validate: error: E230: argument --expect: expected metric=value, got '{claim}'; write the claim as NAME=VALUE, such as --expect perma_hasten=true\n", error, StringComparison.Ordinal);
    }

    [Fact]
    public void A_dangling_expect_is_a_usage_error()
    {
        (int code, _, string error) = Run("validate", BuildDirectory, "--expect");

        Assert.Equal(2, code);
        Assert.EndsWith("coh-engine validate: error: E230: argument --expect: expected one argument; give a value after --expect\n", error, StringComparison.Ordinal);
    }

    [Fact]
    public void A_mbd_file_cannot_be_checked_against_a_claim()
    {
        BuildFixture fixture = Store.Build(Clean);
        FixedSource source = new(new MbdValidationInput(fixture.Powers, fixture.Slots.ToDictionary(entry => entry.BuildIndex, entry => entry.Slots), new MbdFormat(new string[8], "49", new Dictionary<int, (int Min, int Max)>())));
        using StringWriter output = new() { NewLine = "\r\n" };
        using StringWriter error = new() { NewLine = "\r\n" };

        int code = CliRunner.Run(["validate", Mbd, "--expect", "resist_min=1", "--mids-dir", Store.MidsDirectory], output, error, source);

        Assert.Equal(1, code);
        Assert.Equal($"error: E163: cannot compute metrics for {Mbd}: --expect needs a Mids dump directory, not a .mbd file, because a .mbd holds no power effects; validate a dump directory instead\n", error.ToString());
    }

    [Fact]
    public void The_help_line_names_the_new_command_and_option()
    {
        (int code, string output, _) = Run("--help");

        Assert.Equal(0, code);
        Assert.Contains("mcp", output, StringComparison.Ordinal);
        Assert.Contains("--expect NAME=VALUE", output, StringComparison.Ordinal);
    }

    private static (int Code, string Output, string Error) Run(params string[] args)
    {
        using StringWriter output = new() { NewLine = "\r\n" };
        using StringWriter error = new() { NewLine = "\r\n" };
        int code = CliRunner.Run(args, output, error);
        return (code, output.ToString(), error.ToString());
    }

    private static string Metric(string name)
    {
        ComputedBuild build = DumpScoring.Compute(BuildDirectory, Store.MidsDirectory);
        return build.Metrics.Single(metric => string.Equals(metric.Name, name, StringComparison.Ordinal)).Value.ToPython();
    }

    private sealed class FixedSource(MbdValidationInput build) : IMbdBuildSource
    {
        public MbdValidationInput Load(string path, SharedFileSet sharedFiles)
        {
            return build;
        }
    }
}
