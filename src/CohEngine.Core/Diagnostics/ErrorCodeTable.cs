namespace CohEngine.Core.Diagnostics;

/// <summary>
/// The one table, keyed by error code, of what an MCP tool error tells the client: a fixed summary of the code and a
/// fixed fix. A tool error is built from this text, the client's own argument and a fixed file name, and from nothing
/// the failure itself says, so no path or system text of the server's reaches the client. The command line keeps the
/// engine's full message.
/// </summary>
public static class ErrorCodeTable
{
    /// <summary>The expected value of a required argument that was not sent.</summary>
    public const string Required = "a value, because the argument is required";

    /// <summary>The expected value of an argument the tool does not take.</summary>
    public const string NoSuchArgument = "nothing, because the tool takes no argument of that name";

    private const string Redump = "re-dump the build from Mids with the current database and call the tool again";

    private const string Reexport = "re-export the build from Mids, or give its Mids dump directory instead";

    private const string CommandLine = "no tool raises this code, so correct the coh-engine command line as its message says";

    private const string Unported = "this build uses a part of the game the engine does not compute yet, so call the tool with a build without that power";

    private const string BadServerData = "the server's own game data is incomplete for this build, so call the tool with another build, or ask the server's operator to refresh the server's data";

    /// <summary>Gets the fixed file names a tool error may name as expected: the files the engine reads by name.</summary>
    public static IReadOnlySet<string> ExpectedFiles { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        "archetypes.json", "assembly_entities.json", "assembly_powers.json", "AttribMod.json", "enhanced_powers.json",
        "enhancement_effects.json", "enhancement_sets.json", "enhancements.json", "enums.json", "incarnates.json",
        "levels.json", "Maths.mhd", "power_assembly.json", "powers.json", "powers_effects.json", "server_data.json",
        "set_bonus_powers.json", "slots.json", "totals.json", "version.json",
    };

    /// <summary>Gets the fixed descriptions of an expected value a tool error may give for an <c>E231</c>: the types the tools' input schemas name, the choices of the chain tool's options, and the two other refusals.</summary>
    public static IReadOnlySet<string> ExpectedValues { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        Required, NoSuchArgument, "a JSON string", "a JSON string or null", "a JSON object or null", "a JSON number or null", "one of melee, ranged, hybrid, all", "one of run, jump, fly",
    };

    /// <summary>Gets the row for every code a tool can surface: every <see cref="ErrorCodes"/> constant.</summary>
    public static IReadOnlyDictionary<string, ErrorCodeRow> Rows { get; } = new Dictionary<string, ErrorCodeRow>(StringComparer.Ordinal)
    {
        [ErrorCodes.E08] = new("a power's magnitude cannot be computed from the build's effect data", Redump),
        [ErrorCodes.E09] = new("the build names an archetype class the engine does not know", Redump),
        [ErrorCodes.E10] = new("a diagnostic carries a severity other than error, warning or info", CommandLine),
        [ErrorCodes.E11] = new("the build's slots, the enhancement database and the modifier tables were not loaded together", Redump),
        [ErrorCodes.E14] = new("a set database was loaded without the inputs it needs beside it", Redump),
        [ErrorCodes.E15] = new("a damage-per-second figure needs a part of the engine that is not ported yet", Unported),
        [ErrorCodes.E16] = new("a profile target points at a breakpoint that is missing or not a number", CommandLine),
        [ErrorCodes.E17] = new("a profile target names a scoring metric the engine does not know", CommandLine),
        [ErrorCodes.E18] = new("a profile target uses a comparison other than ==, >= or <=", CommandLine),
        [ErrorCodes.E19] = new("an archetype name matches no single archetype the engine knows", Redump),
        [ErrorCodes.E20] = new("the build slots an incarnate power whose effect the engine does not compute yet", "no tool can compute this build's totals or scores yet, so use a build without that incarnate power"),
        [ErrorCodes.E21] = new("incarnate powers were loaded without the enhancement inputs they need", Redump),
        [ErrorCodes.E22] = new("a powerset in the server's game data lists a different number of power names and display names", BadServerData),
        [ErrorCodes.E30] = new("the damage sources outside the attack chain claim more than the whole timeline", CommandLine),
        [ErrorCodes.E31] = new("a damage-model input lacks a key the engine reads", Redump),
        [ErrorCodes.E32] = new("the server's game data has no archetype file for the build's class", BadServerData),
        [ErrorCodes.E33] = new("the server's game data has a file the engine cannot read", BadServerData),
        [ErrorCodes.E35] = new("the server's game data has no power file for a power the build uses", BadServerData),
        [ErrorCodes.E36] = new("a power in the server's game data has an effect area the planner does not know", BadServerData),
        [ErrorCodes.E37] = new("a power in the server's game data carries no effect the planner can price", BadServerData),
        [ErrorCodes.E38] = new("an entity file in the server's game data cannot be read", BadServerData),
        [ErrorCodes.E40] = new("the build directory lacks a dump file the planner reads", "give buildDir as a complete Mids dump directory, or re-dump the build"),
        [ErrorCodes.E41] = new("the build's dump files disagree on which powers the build holds", Redump),
        [ErrorCodes.E42] = new("a damage effect in the build's dump is missing from the server's game data", BadServerData),
        [ErrorCodes.E43] = new("the server's damage reference data cannot be read", BadServerData),
        [ErrorCodes.E45] = new("the share of the timeline left for the attack chain is outside 0 to 1", CommandLine),
        [ErrorCodes.E46] = new("the build's level 1 picks are not a primary power and then a secondary power", "correct the level 1 picks in the build in Mids, then call the tool again"),
        [ErrorCodes.E47] = new("the build places a slot in a power before that power is picked", "correct the slot levels in the build in Mids, then call the tool again"),
        [ErrorCodes.E48] = new("the build names a different number of slot levels than the slots it adds to a power", "correct the slot levels in the build in Mids, then call the tool again"),
        [ErrorCodes.E49] = new("the build adds more slots than the level schedule grants", "remove the extra slots from the build in Mids, then call the tool again"),
        [ErrorCodes.E50] = new("a damage-model assumption is outside its range", CommandLine),
        [ErrorCodes.E55] = new("an aura in the build has no positive tick period", Redump),
        [ErrorCodes.E56] = new("the hybrid melee share is outside 0 to 1", CommandLine),
        [ErrorCodes.E57] = new("the target resistance assumption is outside -1 to 0.95", CommandLine),
        [ErrorCodes.E60] = new("a pet the build summons has no entity file in the server's game data", BadServerData),
        [ErrorCodes.E61] = new("a pet power uses a modifier table that AttribMod.json lacks", "give midsDb as the directory holding the AttribMod.json dumped with the build, or leave midsDb out to plan without pets"),
        [ErrorCodes.E62] = new("a pet's summon duration is in a form the engine does not read", BadServerData),
        [ErrorCodes.E63] = new("a pet's damage data cannot be read", BadServerData),
        [ErrorCodes.E64] = new("a power priced as a pet summon does not summon a pet", Redump),
        [ErrorCodes.E65] = new("a file the attack-chain planner reads is missing, or the form asked for is not one of the build's", "give buildDir as a Mids dump directory holding totals.json and midsDir, by default two levels above buildDir, as the shared dump directory holding archetypes.json, and send options.form as one of the build's forms or leave it out"),
        [ErrorCodes.E66] = new("the build summons pets and no pet data was given", "give midsDb as the directory holding AttribMod.json, or leave the pets out of the question"),
        [ErrorCodes.E67] = new("a planning assumption is not KEY=VALUE with a finite number", CommandLine),
        [ErrorCodes.E68] = new("the planning target is neither single nor spawn:N", "send options.target as single or as spawn:N with N of 1 or more, or leave it out", "options.target"),
        [ErrorCodes.E69] = new("the build has no speed for the movement mode asked for", "send options.move as run or jump, or as fly only for a build with a flight power", "options.move"),
        [ErrorCodes.E70] = new("the ranged standoff is not a positive number of feet", "send options.standoff as a number of feet above 0, or leave it out", "options.standoff"),
        [ErrorCodes.E71] = new("no power in the build deals damage or buffs damage, so there is no attack chain to plan", "call the tool with a build that has attacks"),
        [ErrorCodes.E72] = new("an input file cannot be read, or is not JSON of the shape the engine reads", "give buildDir as a complete Mids dump directory and midsDir, by default two levels above buildDir, as the directory holding the shared dumps, and re-dump the build if a file is damaged"),
        [ErrorCodes.E73] = new("the build file does not have the number of power sets Mids writes", Reexport),
        [ErrorCodes.E74] = new("the build file gives an enhancement a level outside the levels it comes in", "correct the enhancement level in the build in Mids, then call the tool again"),
        [ErrorCodes.E75] = new("the build file's character level is not a level the reader takes", Reexport),
        [ErrorCodes.E76] = new("the build file's class is not in the shared archetype table", "give midsDir as the shared dump directory dumped with the current Mids database, or re-dump it"),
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
        [ErrorCodes.StreamTruncated] = new("the build file ends before the reader expected", Reexport),
        [ErrorCodes.LengthPrefixTooLong] = new("a length in the build file is longer than the format allows", Reexport),
        [ErrorCodes.ShareEnvelope] = new("a Mids share block lacks its header line or payload", Reexport),
        [ErrorCodes.SharePayload] = new("a Mids share payload cannot be decoded", Reexport),
        [ErrorCodes.MagicMissing] = new("the build file does not start the way a Mids build file does", Reexport),
        [ErrorCodes.VersionTooNew] = new("the build file was saved by a newer Mids than the reader knows", "re-save the build from an older Mids, or give its Mids dump directory instead"),
        [ErrorCodes.Unsupported] = new("the build file uses a form the reader does not take, or names a class it does not know", "re-save the build from Mids as a .mbd, or give its Mids dump directory instead"),
        [ErrorCodes.EnumOutOfRange] = new("the build file names a value outside the list the reader knows", Reexport),
        [ErrorCodes.DocumentUnreadable] = new("the .mbd file is not valid JSON, or lacks a field Mids always writes", "re-save the build from Mids as a .mbd, then call the tool again"),
        [ErrorCodes.StringEncoding] = new("a text in the build file is not valid UTF-8", Reexport),
        [ErrorCodes.E160] = new("a validate --expect claim does not match the computed number", CommandLine),
        [ErrorCodes.E161] = new("a validate --expect names neither a metric nor a defense or resistance total", CommandLine),
        [ErrorCodes.E162] = new("a validate --expect value does not fit the number it names", CommandLine),
        [ErrorCodes.E163] = new("validate --expect was given a .mbd file", CommandLine),
        [ErrorCodes.E164] = new("a path the tool needs was not given, does not exist, or is a directory where a file is needed", "give an existing directory for buildDir, midsDir and midsDb and an existing file for a .mbd buildDir, attribModPath and mathsPath, give midsDir with a .mbd buildDir or a buildDir at or next to the filesystem root, and give attribModPath and mathsPath when midsDir is a filesystem root"),
        [ErrorCodes.E166] = new("the loaded set-bonus data holds no set of that name", "check the set's UID spelling against the Mids database"),
        [ErrorCodes.E167] = new("the build's dump holds no power of that full name", "check the full name against the dump's powers_effects.json"),
        [ErrorCodes.E168] = new("the shared enums.json has no name for an index in the build's totals", "give midsDir as the shared dump directory dumped with the build, which holds the matching enums.json"),
        [ErrorCodes.E180] = new("the tool computes from a Mids dump and was given a .mbd file, which holds no power effects", "give the build's Mids dump directory as buildDir, or call check_legality, check_hard_limits or check_slotting, which take a .mbd", "buildDir"),
        [ErrorCodes.E190] = new("two entries of the raw-data zip map to one canonical path", CommandLine),
        [ErrorCodes.E191] = new("an entry of the raw-data zip resolves outside the target folder", CommandLine),
        [ErrorCodes.E192] = new("the extract-canonical target folder cannot be written", CommandLine),
        [ErrorCodes.E200] = new("a page fetch failed", CommandLine),
        [ErrorCodes.E201] = new("a site's robots.txt refused access, so nothing on that site is fetched", CommandLine),
        [ErrorCodes.E202] = new("a site's robots.txt could not be read, so nothing on that site is fetched", CommandLine),
        [ErrorCodes.E203] = new("the release-notes category browser could not be read", CommandLine),
        [ErrorCodes.E204] = new("the wiki's patch-notes index could not be read", CommandLine),
        [ErrorCodes.E205] = new("a page of a beta patch-notes listing could not be read", CommandLine),
        [ErrorCodes.E206] = new("a patch-notes entry parsed to no change lines", CommandLine),
        [ErrorCodes.E207] = new("the canonical data names no powerset, so no patch-notes heading can name one", CommandLine),
        [ErrorCodes.E208] = new("a patch-notes source was not read completely", CommandLine),
        [ErrorCodes.E209] = new("a patch-notes entry's file name is not a plain name inside the output folder", CommandLine),
        [ErrorCodes.E210] = new("the source-material root is missing or is not a directory", CommandLine),
        [ErrorCodes.E211] = new("the source-material root holds no capture with front matter", CommandLine),
        [ErrorCodes.E212] = new("a capture's front matter has no title", CommandLine),
        [ErrorCodes.E213] = new("every capture was withheld by the name filter", CommandLine),
        [ErrorCodes.E214] = new("the source manifest could not be written", CommandLine),
        [ErrorCodes.E215] = new("the name filter has no name to withhold", CommandLine),
        [ErrorCodes.E216] = new("a line of a guides ledger is not a ledger row", CommandLine),
        [ErrorCodes.E217] = new("a capture file is not valid UTF-8", CommandLine),
        [ErrorCodes.E220] = new("a site's robots.txt disallows a page, so it is not fetched", CommandLine),
        [ErrorCodes.E221] = new("a page is not fetched because the site's robots.txt was refused or unreadable", CommandLine),
        [ErrorCodes.E222] = new("a link or redirect leaves the site being read, so it is not fetched", CommandLine),
        [ErrorCodes.E223] = new("a page took a parsing pattern past its time limit", CommandLine),
        [ErrorCodes.E224] = new("a file under the patch-notes folder or its cache could not be read or written", CommandLine),
        [ErrorCodes.E225] = new("a patch-notes index line or record is not what the command wrote", CommandLine),
        [ErrorCodes.E226] = new("a beta listing declares more pages than are read", CommandLine),
        [ErrorCodes.E227] = new("a listing page answered but named no link", CommandLine),
        [ErrorCodes.E230] = new("a command line the command does not take", CommandLine),
        [ErrorCodes.E231] = new("an argument is missing, is not one the tool takes, or is not of the type or value the tool's input schema gives", "send every argument the tool's input schema requires and no other, each of the type and value it gives, to a tool that is on offer"),
        [ErrorCodes.E232] = new("the server failed while running the tool, for a reason it does not send to clients", "call the tool again, and if it fails the same way, ask the server's operator to run the matching coh-engine command, which prints the cause"),
    };
}
