using CohEngine.Core.Damage;
using CohEngine.Core.Diagnostics;

namespace CohEngine.Core.Chain;

/// <summary>A planned build: the reports the <c>chain</c> command prints and the MCP <c>chain</c> tool returns, computed once for both.</summary>
/// <param name="Setup">The loaded build.</param>
/// <param name="Reports">One report per stance and form.</param>
public sealed record ChainRun(ChainSetup Setup, IReadOnlyList<StanceReport> Reports)
{
    /// <summary>The stance names a plan accepts: one stance, or <c>all</c> for melee, ranged and hybrid.</summary>
    public static readonly IReadOnlyList<string> StanceChoices = ["melee", "ranged", "hybrid", "all"];

    /// <summary>Gets the exit code by the standard rule: 1 on an error finding, 2 on warnings only, otherwise 0.</summary>
    public int ExitCode => DiagnosticFormatter.ExitCode(Reports.SelectMany(report => report.Diagnostics));

    /// <summary>Loads the build and plans its chains.</summary>
    /// <param name="request">The inputs.</param>
    /// <param name="stance">One of <see cref="StanceChoices"/>.</param>
    /// <param name="form">The one form to plan, or null for every form of the build.</param>
    /// <param name="display">The build path the diagnostics name.</param>
    /// <returns>The run.</returns>
    public static ChainRun Plan(ChainRequest request, string stance, string? form, string display)
    {
        ChainSetup setup = ChainReport.BuildChainSetup(request);
        Stance[] stances = EnumText.TryParseStance(stance, out Stance chosen) ? [chosen] : [Stance.Melee, Stance.Ranged, Stance.Hybrid];
        return new ChainRun(setup, ChainReport.RunChain(setup, stances, display, form is null ? null : [form]));
    }

    /// <summary>The reports as the JSON array <c>chain --format json</c> prints, without a trailing newline.</summary>
    /// <returns>The JSON text.</returns>
    public string Json()
    {
        return PyJson.Dumps(Reports.Select(report => (object?)ChainReport.StanceToJson(Setup, report)).ToList());
    }

    /// <summary>The reports as <c>chain --format text</c> prints them, a blank line between stances, without a trailing newline.</summary>
    /// <returns>The text.</returns>
    public string Text()
    {
        return string.Join("\n\n", Reports.Select(report => ChainReport.StanceToText(Setup, report)));
    }
}
