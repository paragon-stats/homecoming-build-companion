namespace CohEngine.Mcp;

/// <summary>
/// The one description of each engine tool, used by the MCP server, by <c>ask</c> and, sentence by sentence, by the
/// reference page <c>docs/engine/mcp-server.md</c>. Each says what the tool does, when to use it and when not to.
/// </summary>
internal static class ToolDescriptions
{
    /// <summary>The <c>rules</c> tool.</summary>
    public const string Rules =
        "List the engine's rule registries: the legality rules, the hard-limit rules, the enhancement aspect handlers and the scoring metrics, each with its id and summary. "
        + "Use it to learn which checks and metrics exist and what an id in a finding means. "
        + "Do not use it to check a build: it reads no build, and its answer is the same for every build.";

    /// <summary>The <c>check_legality</c> tool.</summary>
    public const string CheckLegality =
        "Check a build's enhancement legality: the placement, unique, mutually exclusive, lone set piece and duplicate set piece rules. "
        + "The findings come back as validate --format json prints them, with exit code 1 on an error, 2 on warnings only and otherwise 0. "
        + "Use it to ask whether the enhancements are allowed where they sit. "
        + "Do not use it for slot, pick, pool or level limits, which check_hard_limits checks, or for slotting advice, which check_slotting gives.";

    /// <summary>The <c>check_hard_limits</c> tool.</summary>
    public const string CheckHardLimits =
        "Check a build against the game's hard limits: added slots, power picks, pools, levels and prerequisites. "
        + "The findings come back as validate --format json prints them, with the exit code rule of check_legality. "
        + "Use it to ask whether the game would accept the build at all. "
        + "Do not use it for enhancement legality, which check_legality checks, or for slotting advice, which check_slotting gives.";

    /// <summary>The <c>check_slotting</c> tool.</summary>
    public const string CheckSlotting =
        "Check how well a build is slotted: enhancements that Enhancement Diversification makes nearly worthless, and the slotting preferences. "
        + "The preferences cover Luck of the Gambler pieces, resistance and survivability uniques, late quality-of-life picks and rarer sets. "
        + "The findings come back as validate --slotting --format json prints them, without the legality and hard-limit findings. "
        + "Use it for advice on a legal build; do not use it to decide whether a build is legal, which check_legality and check_hard_limits answer.";

    /// <summary>The <c>score</c> tool.</summary>
    public const string Score =
        "Compute a build dump's registered scoring metrics: the positional defense minimum, the minimum resistance, perma-Hasten and perma-Domination. "
        + "Each metric comes back as a number or a true-or-false flag, computed from the dump's power effects. "
        + "Use it to check a claim about one of these four metrics. "
        + "Do not use it for one total such as fire resistance, which totals gives, and do not give it a .mbd file, which holds no power effects.";

    /// <summary>The <c>totals</c> tool.</summary>
    public const string Totals =
        "Compute a build dump's base totals, uncapped and capped: defense and resistance per damage type as percentages, and the other totals. "
        + "The other totals are mez protection and resistance, debuff resistance, recovery, recharge, movement and the remaining single values. "
        + "Use it for any stated defense, resistance or other total of the build. "
        + "Do not use it for the four scoring metrics, which score gives, and do not give it a .mbd file, which holds no power effects.";

    /// <summary>The <c>set_bonus_lookup</c> tool.</summary>
    public const string SetBonusLookup =
        "Look up an enhancement set's bonuses by the set's name (its UID), ignoring case. "
        + "Each magnitude comes back resolved for the build's class, with a percentage where the game shows one, so no scale arithmetic is needed. "
        + "Use it to learn what a set grants at each piece count. "
        + "Do not use it to learn which bonuses the build already has, which totals gives; a set it does not know comes back as an unknown result.";

    /// <summary>The <c>power_lookup</c> tool.</summary>
    public const string PowerLookup =
        "Look up one power by its full name, such as Scrapper_Melee.Dark_Melee.Shadow_Punch, in a build dump's powers data. "
        + "It gives the game levels the power opens at and was taken at, its base recharge, cast time and endurance cost, its effect types and its prerequisites. "
        + "Use it for facts about one power of the build. "
        + "Do not use it for enhanced values, which totals gives, or to search by a display name; a name it does not know comes back as an unknown result.";

    /// <summary>The <c>chain</c> tool.</summary>
    public const string Chain =
        "Plan a build dump's attack chains: the rotation, its cycle time, damage per second and endurance cost, and the alternatives, one plan per stance. "
        + "The planning options stance, form, target, move and standoff keep the command line's defaults when left out. "
        + "Use it for questions about attack order, damage per second or endurance drain while attacking. "
        + "Do not use it for defense, resistance or other totals, which totals gives, and do not give it a .mbd file, which holds no power effects.";

    /// <summary>The <c>validate</c> tool <c>ask</c> offers for a <c>.mbd</c> build in place of the dump tools.</summary>
    public const string ValidateFile =
        "Validate the build file against the legality, hard-limit and format rules, as coh-engine validate does for a .mbd file. "
        + "The findings come back as validate --format json prints them. "
        + "Use it for every question about whether the build is legal. "
        + "Do not ask it for totals, metrics or chains: a .mbd file holds no power effects, so this is the only check on offer for it.";

    /// <summary>Gets every description by tool name, in the order the reference page lists them.</summary>
    public static IReadOnlyList<(string Tool, string Description)> All { get; } =
    [
        ("rules", Rules),
        ("check_legality", CheckLegality),
        ("check_hard_limits", CheckHardLimits),
        ("check_slotting", CheckSlotting),
        ("score", Score),
        ("totals", Totals),
        ("set_bonus_lookup", SetBonusLookup),
        ("power_lookup", PowerLookup),
        ("chain", Chain),
        ("validate", ValidateFile),
    ];
}
