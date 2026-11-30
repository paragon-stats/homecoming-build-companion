using System.Text.RegularExpressions;

using CohEngine.Core.Registry;

namespace CohEngine.Core.Diagnostics;

/// <summary>
/// The one table, keyed by error code, of what an MCP tool error tells the client: a fixed summary of the code and a
/// fixed fix. It holds a row for every code a tool or <c>ask</c>'s tool catalog can raise, and for no other; a code with
/// no row is sent as <c>E232</c>. A tool error is built from this text, the client's own argument and a fixed file name
/// or value, and from nothing the failure itself says, so no path or system text of the server's reaches the client. The
/// command line keeps the engine's full message.
/// </summary>
public static partial class ErrorCodeTable
{
    /// <summary>The expected value of a required argument that was not sent.</summary>
    public const string Required = "a value, because the argument is required";

    /// <summary>The expected value of an argument the tool does not take.</summary>
    public const string NoSuchArgument = "nothing, because the tool takes no argument of that name";

    /// <summary>The expected value of a top-level argument that is a member of the chain tool's <c>options</c>.</summary>
    public const string MemberOfOptions = "nothing at the top level, because it is a member of options";

    /// <summary>The expected value of an argument whose schema type has no fixed phrase, or names a type the check does not know.</summary>
    public const string SchemaType = "a value of the type the tool's input schema gives";

    /// <summary>The expected value of a chain form that is not one of the build's.</summary>
    public const string BuildForm = "one of the build's forms, or nothing for its own";

    /// <summary>The expected value of a tool name the model called that is not on offer.</summary>
    public const string ToolOnOffer = "the name of a tool on offer";

    /// <summary>The expected value of <c>ask</c>'s standoff, which the model sends as text.</summary>
    public const string StandoffText = "a number of feet written as text, such as 30";

    private const string Redump = "re-dump the build from Mids with the current database and call the tool again";

    private const string Unported = "this build uses a part of the game the engine does not compute yet, so call the tool with a build without that power";

    private const string BadServerData = "the server's own game data is incomplete for this build, so call the tool with another build, or ask the server's operator to refresh the server's data";

    private const string MbdFix = "give midsDir as the shared dump directory dumped with the current Mids database, or re-dump it";

    /// <summary>Gets the JSON Schema type names the tools' argument check knows.</summary>
    public static IReadOnlyList<string> JsonTypes { get; } = ["string", "number", "integer", "boolean", "object", "array", "null"];

    /// <summary>Gets the fixed file names a tool error may name as expected: the files the engine reads by name, the <c>.mbd</c> shared files among them.</summary>
    public static IReadOnlySet<string> ExpectedFiles { get; } = new HashSet<string>(
        [
            .. BuildPaths.MbdSharedFiles, "assembly_entities.json", "assembly_powers.json", "AttribMod.json", "enhanced_powers.json",
            "enums.json", "incarnates.json", "Maths.mhd", "power_assembly.json", "powers_effects.json", "slots.json", "totals.json",
        ],
        StringComparer.Ordinal);

    /// <summary>Gets the fixed descriptions of an expected value: each JSON type alone or with null, the chain tool's choices, and the refusals above.</summary>
    public static IReadOnlySet<string> ExpectedValues { get; } = new HashSet<string>(
        [
            Required, NoSuchArgument, MemberOfOptions, SchemaType, BuildForm, ToolOnOffer, StandoffText,
            "one of melee, ranged, hybrid, all", "one of run, jump, fly",
            .. JsonTypes.Select(type => "a JSON " + type), .. JsonTypes.Select(type => $"a JSON {type} or null"),
        ],
        StringComparer.Ordinal);

    /// <summary>Gets the row for every code a tool can raise.</summary>
    public static IReadOnlyDictionary<string, ErrorCodeRow> Rows { get; } = new Dictionary<string, ErrorCodeRow>(StringComparer.Ordinal)
    {
        [ErrorCodes.E08] = new("a power's magnitude cannot be computed from the build's effect data", Redump),
        [ErrorCodes.E20] = new("the build slots an incarnate power whose effect the engine does not compute yet", "no tool can compute this build's totals or scores yet, so use a build without that incarnate power"),
        [ErrorCodes.E30] = new("the build's summons, patches and click buffs claim more than the whole timeline", Redump),
        [ErrorCodes.E31] = new("a damage-model input lacks a key the engine reads", Redump),
        [ErrorCodes.E32] = new("the server's game data has no archetype file for the build's class", BadServerData),
        [ErrorCodes.E33] = new("a file the planner reads is not JSON", Redump),
        [ErrorCodes.E35] = new("the server's game data has no power file for a power the build uses", BadServerData),
        [ErrorCodes.E36] = new("a power in the server's game data has an effect area the planner does not know", BadServerData),
        [ErrorCodes.E38] = new("an entity file in the server's game data cannot be read", BadServerData),
        [ErrorCodes.E40] = new("the build directory lacks a dump file the planner reads", "give buildDir as a complete Mids dump directory, or re-dump the build"),
        [ErrorCodes.E41] = new("the build's dump files disagree on which powers the build holds", Redump),
        [ErrorCodes.E42] = new("a damage effect in one of the build's dump files is missing from the other", Redump),
        [ErrorCodes.E43] = new("the build's damage dump files cannot be read", Redump),
        [ErrorCodes.E45] = new("the build's summons, patches and click buffs leave no share of the timeline for the attack chain", Redump),
        [ErrorCodes.E55] = new("an aura in the build has no positive tick period", Redump),
        [ErrorCodes.E61] = new("a power uses a modifier table that AttribMod.json lacks", "give midsDb as the directory holding the AttribMod.json dumped with the build, or leave midsDb out to plan without pets"),
        [ErrorCodes.E63] = new("a pet's damage data cannot be read", BadServerData),
        [ErrorCodes.E65] = new(
            "a file the attack-chain planner reads is missing, or the form asked for is not one of the build's",
            "give buildDir as a Mids dump directory holding totals.json, and midsDir, by default two levels above buildDir, as the shared dump directory holding archetypes.json",
            Fixes: new Dictionary<string, string>(StringComparer.Ordinal) { ["options.form"] = "send options.form as one of the build's forms, or leave it out to plan the build's own" }),
        [ErrorCodes.E66] = new("the build summons pets and no pet data was given", "give midsDb as the directory holding the AttribMod.json dumped with the build, which a build that summons pets needs"),
        [ErrorCodes.E68] = new("the planning target is neither single nor spawn:N", "send options.target as single or as spawn:N with N of 1 or more, or leave it out", "options.target"),
        [ErrorCodes.E69] = new("the build has no speed for the movement mode asked for", "send options.move as run or jump, or as fly only for a build with a flight power", "options.move"),
        [ErrorCodes.E70] = new("the ranged standoff is not a positive number of feet", "send options.standoff as a number of feet above 0, or leave it out", "options.standoff"),
        [ErrorCodes.E71] = new("no power in the build deals damage or buffs damage, so there is no attack chain to plan", "call the tool with a build that has attacks"),
        [ErrorCodes.E72] = new("an input file cannot be read, or is not JSON of the shape the engine reads", "give buildDir as a complete Mids dump directory and midsDir, by default two levels above buildDir, as the directory holding the shared dumps, and re-dump the build if a file is damaged"),
        [ErrorCodes.E77] = new("the build file names a power the shared powers.json lacks", "give midsDir as the shared dump directory dumped with the current Mids database, or replace the power in the build"),
        [ErrorCodes.E78] = new("the build file slots an enhancement the shared enhancements.json lacks", "give midsDir as the shared dump directory dumped with the current Mids database, or replace the enhancement in the build"),
        [ErrorCodes.E85] = new("a build power in the dump's assembly export lacks a key the engine reads", Redump),
        [ErrorCodes.E86] = new("the dump's assembly export has no record for a power the build holds", Redump),
        [ErrorCodes.E88] = new("a power redirects to another power the dump's assembly export does not carry", Redump),
        [ErrorCodes.E89] = new("an assembled power needs a powerset or entity the dump's assembly_entities.json does not hold", Redump),
        [ErrorCodes.E90] = new("an assembled power points at a record the dump's assembly inputs do not hold", Redump),
        [ErrorCodes.E91] = new("a granted power is gated on a special case the engine does not compute yet", Unported),
        [ErrorCodes.E92] = new("an effect condition in the dump has a type other than Active, Taken or Stacks", Redump),
        [ErrorCodes.E93] = new("an effect condition in the dump has a value in a form the engine does not read", Redump),
        [ErrorCodes.E94] = new("an effect in the dump counts a different number of conditions than it holds", Redump),
        [ErrorCodes.EnumOutOfRange] = new("the build file names a value outside the list the reader knows", "re-export the build from Mids, or give its Mids dump directory instead"),
        [ErrorCodes.DocumentUnreadable] = new("the .mbd file or the shared version.json is not valid JSON, or lacks a field Mids always writes", "re-save the build from Mids as a .mbd, and " + MbdFix),
        ["H-ENH-001"] = new("the build slots a set enhancement in a power that does not take that set", "move the piece in Mids to a power that takes the set or remove it, then re-dump the build and call the tool again"),
        ["H-ENH-002"] = new("the build slots a set enhancement whose set the shared enhancement_sets.json does not hold", "give midsDir as the shared dump directory dumped with the build, or remove the piece in Mids and re-dump the build"),
        [ErrorCodes.E164] = new(
            "a path the tool needs was not given, does not exist, or is a directory where a file is needed",
            "give each path argument as an existing directory or file, as the tool's input schema describes it",
            Fixes: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["buildDir"] = "give buildDir as an existing Mids dump directory, or as an existing .mbd file for check_legality, check_hard_limits and check_slotting",
                ["midsDir"] = "give midsDir as the existing directory holding the shared dumps, which a .mbd buildDir and a buildDir at or next to the filesystem root need, and when it is a filesystem root also give attribModPath and mathsPath where the tool takes them, or else a shared dump directory below the root",
                ["midsDb"] = "give midsDb as an existing directory holding AttribMod.json, which a build that summons pets needs",
                ["attribModPath"] = "give attribModPath as an existing AttribMod.json file, or leave it out to use the one beside the shared dump directory",
                ["mathsPath"] = "give mathsPath as an existing Maths.mhd file, or leave it out to use the one beside the shared dump directory",
            }),
        [ErrorCodes.E168] = new("the shared enums.json has no name for an index in the build's totals", "give midsDir as the shared dump directory dumped with the build, which holds the matching enums.json"),
        [ErrorCodes.E180] = new("the tool computes from a Mids dump and was given a .mbd file, which holds no power effects", "give the build's Mids dump directory as buildDir, or call check_legality, check_hard_limits or check_slotting, which take a .mbd", "buildDir"),
        [ErrorCodes.E231] = new("an argument is missing, is not one the tool takes, or is not of the type or value the tool's input schema gives", "send every argument the tool's input schema requires and no other, each of the type and value it gives, to a tool that is on offer"),
        [ErrorCodes.E232] = new("the server failed while running the tool, for a reason it does not send to clients", "call the tool again, and if it fails the same way, ask the server's operator to run the matching coh-engine command, which prints the cause"),
    };

    /// <summary>Gets the row of a rule identifier, such as <c>H-SLOT-001</c>, that has no row of its own: a build that breaks a game rule.</summary>
    public static ErrorCodeRow RuleRow { get; } = new(
        "the build breaks one of the game's rules for powers, slots or enhancements",
        "call check_legality, check_hard_limits or check_slotting for the finding and its fix, correct the build in Mids, re-dump it and call the tool again");

    /// <summary>Gets the rule identifiers the rule registry names, in its rules' identifiers and summaries.</summary>
    public static IReadOnlySet<string> RegistryRules { get; } = new HashSet<string>(
        RuleRegistry.Legality.Concat(RuleRegistry.HardLimits).Concat(RuleRegistry.Slotting).SelectMany(rule => RuleIdentifier.Matches(rule.Id + " " + rule.Summary).Select(match => match.Value)),
        StringComparer.Ordinal);

    [GeneratedRegex(@"[HP]-[A-Z]+-[0-9]+", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex RuleIdentifier { get; }

    /// <summary>The row for a code: its own, or <see cref="RuleRow"/> for a rule the registry names without a row of its own, so such a rule is never sent as <c>E232</c>.</summary>
    /// <param name="code">An error code or rule identifier.</param>
    /// <returns>The row, or null for a code with none.</returns>
    public static ErrorCodeRow? RowFor(string code)
    {
        ArgumentNullException.ThrowIfNull(code);
        return Rows.GetValueOrDefault(code) ?? (RegistryRules.Contains(code) ? RuleRow : null);
    }

    /// <summary>Whether a text is one a tool error may give as expected: a fixed file name or a fixed value.</summary>
    /// <param name="text">The text.</param>
    /// <returns>True when it is in <see cref="ExpectedFiles"/> or <see cref="ExpectedValues"/>.</returns>
    public static bool IsExpected(string text)
    {
        return ExpectedFiles.Contains(text) || ExpectedValues.Contains(text);
    }
}
