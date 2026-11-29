using System.Globalization;
using System.Text.Json;

using CohEngine.Core.Diagnostics;

namespace CohEngine.Mcp;

/// <summary>The <see cref="EngineTools"/> as a list of specs; each spec is a call into the same method the MCP server runs.</summary>
public static class EngineToolCatalog
{
    private const string OptionsPrefix = "options.";

    private const string NoArguments = """{"type":"object","properties":{}}""";

    private const string SetNameSchema = """{"type":"object","properties":{"setName":{"type":"string","description":"The set's UID, as the Mids database spells it."}},"required":["setName"]}""";

    private const string FullNameSchema = """{"type":"object","properties":{"fullName":{"type":"string","description":"The power's full name, for example Scrapper_Melee.Dark_Melee.Shadow_Punch."}},"required":["fullName"]}""";

    private const string ChainSchema = """{"type":"object","properties":{"stance":{"type":"string","enum":["melee","ranged","hybrid","all"],"description":"The stance to plan; all by default."},"form":{"type":"string","description":"The form to plan for; the build's own by default."},"target":{"type":"string","description":"single, or spawn:N for a spawn of N; single by default."},"move":{"type":"string","enum":["run","jump","fly"],"description":"How the character moves between attacks; run by default."},"standoff":{"type":"string","description":"The ranged standoff in feet, as a number; the default when omitted."}}}""";

    /// <summary>Gets the tools that work on a Mids dump directory.</summary>
    public static IReadOnlyList<EngineToolSpec> DumpTools { get; } =
    [
        new("rules", ToolDescriptions.Rules, NoArguments, (_, _, _) => JsonSerializer.Serialize(EngineTools.Rules(), McpJsonContext.Default.RulesResult)),
        new("check_legality", ToolDescriptions.CheckLegality, NoArguments, (build, mids, _) => JsonSerializer.Serialize(EngineTools.CheckLegality(build, mids), McpJsonContext.Default.DiagnosticsResult)),
        new("check_hard_limits", ToolDescriptions.CheckHardLimits, NoArguments, (build, mids, _) => JsonSerializer.Serialize(EngineTools.CheckHardLimits(build, mids), McpJsonContext.Default.DiagnosticsResult)),
        new("check_slotting", ToolDescriptions.CheckSlotting, NoArguments, (build, mids, _) => JsonSerializer.Serialize(EngineTools.CheckSlotting(build, mids), McpJsonContext.Default.DiagnosticsResult)),
        new("score", ToolDescriptions.Score, NoArguments, (build, mids, _) => JsonSerializer.Serialize(EngineTools.Score(build, mids), McpJsonContext.Default.ScoreResult)),
        new("totals", ToolDescriptions.Totals, NoArguments, (build, mids, _) => JsonSerializer.Serialize(EngineTools.Totals(build, mids), McpJsonContext.Default.TotalsResult)),
        new("set_bonus_lookup", ToolDescriptions.SetBonusLookup, SetNameSchema, (build, mids, arguments) => JsonSerializer.Serialize(EngineTools.SetBonusLookup(Required(arguments, "setName"), build, mids), McpJsonContext.Default.SetBonusResult)),
        new("power_lookup", ToolDescriptions.PowerLookup, FullNameSchema, (build, _, arguments) => JsonSerializer.Serialize(EngineTools.PowerLookup(Required(arguments, "fullName"), build), McpJsonContext.Default.PowerResult)),
        new("chain", ToolDescriptions.Chain, ChainSchema, (build, mids, arguments) => JsonSerializer.Serialize(EngineTools.Chain(build, mids, options: ChainOptionsOf(arguments)), McpJsonContext.Default.ChainResult)),
    ];

    /// <summary>Runs a tool; an engine failure comes back as text for the model instead of an exception.</summary>
    /// <param name="spec">The tool.</param>
    /// <param name="buildDirectory">The build's Mids dump directory.</param>
    /// <param name="arguments">The model's arguments by name.</param>
    /// <param name="midsDirectory">The shared dump directory, or null for the build directory's grandparent.</param>
    /// <returns>The tool's JSON result, or <c>error: </c> and the tool error <see cref="ToolErrors"/> builds, as the MCP server sends it.</returns>
    public static string Call(EngineToolSpec spec, string buildDirectory, IReadOnlyDictionary<string, string> arguments, string? midsDirectory = null)
    {
        ArgumentNullException.ThrowIfNull(spec);
        try
        {
            return spec.Run(buildDirectory, midsDirectory, arguments);
        }
        catch (Exception exception) when (InputErrors.Handles(exception))
        {
            return "error: " + ToolErrors.Describe(exception, name => ArgumentOf(arguments, name));
        }
    }

    // The model sends the planning options flat, so options.stance is its stance; the build paths are the command line's, not the model's.
    private static ToolArgument ArgumentOf(IReadOnlyDictionary<string, string> arguments, string name)
    {
        string flat = name.StartsWith(OptionsPrefix, StringComparison.Ordinal) ? name[OptionsPrefix.Length..] : name;
        return new ToolArgument(flat, arguments.GetValueOrDefault(flat));
    }

    private static string? Optional(IReadOnlyDictionary<string, string> arguments, string name)
    {
        return arguments.GetValueOrDefault(name);
    }

    // The model gives the planning options as flat text arguments; one left out is null, which keeps the tool's default.
    private static ChainOptions ChainOptionsOf(IReadOnlyDictionary<string, string> arguments)
    {
        return new ChainOptions(Optional(arguments, "stance"), Optional(arguments, "form"), Optional(arguments, "target"), Optional(arguments, "move"), Standoff(arguments));
    }

    private static double? Standoff(IReadOnlyDictionary<string, string> arguments)
    {
        string? text = Optional(arguments, "standoff");
        if (text is null)
        {
            return null;
        }

        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double feet)
            ? feet
            : throw new EngineException($"{ErrorCodes.E231}: the argument standoff is '{text}', not a number; give the standoff in feet, such as 30") { Argument = "standoff" };
    }

    private static string Required(IReadOnlyDictionary<string, string> arguments, string name)
    {
        return arguments.TryGetValue(name, out string? value) ? value : throw new EngineException($"{ErrorCodes.E231}: the tool needs the argument {name}; call it again with {name} set") { Argument = name };
    }
}
