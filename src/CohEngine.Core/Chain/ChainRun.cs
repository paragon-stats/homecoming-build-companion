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

    /// <summary>
    /// The files the plan was read from, in a fixed order: <c>totals.json</c> and the damage-reference files of the
    /// directory the totals came from (the clicks-off dump when there is one, else the build's), the shared
    /// <c>archetypes.json</c>, <c>strategy/breakpoints.json</c>, <c>AttribMod.json</c> when pets are priced, and last the
    /// canonical data's <c>manifest.json</c>, which stands for the many canonical files the planner reads.
    /// </summary>
    /// <param name="request">The request the run was planned from.</param>
    /// <returns>The paths.</returns>
    public IReadOnlyList<string> ReadFiles(ChainRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        string root = request.RepoRoot ?? ChainPaths.RepoRoot();
        return
        [
            Path.Join(Setup.Source, "totals.json"),
            .. DamageReference.Files.Select(file => Path.Join(Setup.Source, file)),
            Path.Join(request.MidsDir, "archetypes.json"),
            Path.Join(root, "strategy", "breakpoints.json"),
            .. request.MidsDb is null ? Array.Empty<string>() : [Path.Join(request.MidsDb, "AttribMod.json")],
            Path.Join(request.Canonical ?? Path.Join(root, "data", "canonical"), "manifest.json"),
        ];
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
