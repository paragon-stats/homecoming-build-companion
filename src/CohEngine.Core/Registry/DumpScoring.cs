using CohEngine.Core.Assembly;
using CohEngine.Core.Data;
using CohEngine.Core.Diagnostics;
using CohEngine.Core.Expressions;
using CohEngine.Core.Maths;
using CohEngine.Core.SetBonuses;
using CohEngine.Core.Totals;

using PowerStats = CohEngine.Core.Totals.PowerStatistics.PowerStats;

namespace CohEngine.Core.Registry;

/// <summary>
/// Computes a build dump's totals and scoring metrics: assembly when the dump carries it, slots, set bonuses and
/// incarnates, then the registered metrics over the result. This is the one pipeline entry; the parity tests call it too.
/// </summary>
public static class DumpScoring
{
    /// <summary>Gets the shared-dump directory <c>validate</c> assumes for a build dump: the build directory's grandparent.</summary>
    /// <param name="buildDirectory">The build's dump directory.</param>
    /// <param name="argument">The argument that names the shared dump directory, which the refusal names; null when there is none.</param>
    /// <returns>The directory.</returns>
    /// <exception cref="EngineException">E164: the build directory is at or next to the filesystem root, so it has no grandparent.</exception>
    public static string DefaultMidsDirectory(string buildDirectory, string? argument = null)
    {
        ArgumentNullException.ThrowIfNull(buildDirectory);
        string full = Path.GetFullPath(Path.TrimEndingDirectorySeparator(buildDirectory));
        return Path.GetDirectoryName(Path.GetDirectoryName(full))
            ?? throw new EngineException($"{ErrorCodes.E164}: cannot derive the shared dump directory from '{buildDirectory}', which is at or next to the filesystem root; pass the shared dump directory explicitly") { Argument = argument };
    }

    /// <summary>Computes a build dump.</summary>
    /// <param name="buildDirectory">The build's dump directory.</param>
    /// <param name="midsDirectory">The shared-dump directory.</param>
    /// <param name="attribModPath"><c>AttribMod.json</c>; by default <c>attribmod/AttribMod.json</c> in the shared directory's parent.</param>
    /// <param name="mathsPath"><c>Maths.mhd</c>; by default in the shared directory's parent.</param>
    /// <returns>The totals and every metric.</returns>
    public static ComputedBuild Compute(string buildDirectory, string midsDirectory, string? attribModPath = null, string? mathsPath = null)
    {
        ArgumentNullException.ThrowIfNull(midsDirectory);
        BuiltBuild built = Build(buildDirectory, LoadShared(midsDirectory, attribModPath, mathsPath));
        PowerStatistics.StatsContext context = new()
        {
            Config = built.Data.Config,
            Tables = built.Tables,
            EnhDb = built.EnhDb,
            GlobalEnhance = built.Result.GlobalEnhance,
            RechargeCap = built.Data.Classes.Classes[built.Data.Classes.NidFromUidClass(built.ClassName)].RechargeCap,
            IncarnateScalar = built.Result.IncarnateAddends?.Scalar ?? new Dictionary<(int BuildIndex, string Aspect), (double PreEd, double PostEd)>(),
        };
        IReadOnlyList<PowerStats> stats = PowerStatistics.ComputeBuildStats(built.RawPowers, built.Slots, context);
        IReadOnlyList<MetricReading> metrics = [.. RuleRegistry.ScoringMetrics.Select(metric => new MetricReading(metric.Info.Id, metric.Evaluate(built.Result.Totals, stats)))];
        return new ComputedBuild(built.ClassName, built.Result.Totals, built.Result.TotalsCapped, metrics);
    }

    /// <summary>Gets the <c>AttribMod.json</c> a computation reads.</summary>
    /// <param name="midsDirectory">The shared-dump directory.</param>
    /// <param name="given">The path the caller named, or null for <c>attribmod/AttribMod.json</c> in the shared directory's parent.</param>
    /// <returns>The path.</returns>
    public static string AttribModPath(string midsDirectory, string? given)
    {
        return given ?? Path.Join(SharedRoot(midsDirectory, "attribModPath"), "attribmod", "AttribMod.json");
    }

    /// <summary>Gets the <c>Maths.mhd</c> a computation reads.</summary>
    /// <param name="midsDirectory">The shared-dump directory.</param>
    /// <param name="given">The path the caller named, or null for <c>Maths.mhd</c> in the shared directory's parent.</param>
    /// <returns>The path.</returns>
    public static string MathsPath(string midsDirectory, string? given)
    {
        return given ?? Path.Join(SharedRoot(midsDirectory, "mathsPath"), "Maths.mhd");
    }

    /// <summary>Gets the directory holding the shared dump directory.</summary>
    /// <param name="midsDirectory">The shared-dump directory.</param>
    /// <param name="argument">The tool argument that names the file wanted beside it, which the refusal names.</param>
    /// <returns>Its parent directory.</returns>
    /// <exception cref="EngineException">E164: the shared directory is a filesystem root.</exception>
    internal static string SharedRoot(string midsDirectory, string argument)
    {
        return Path.GetDirectoryName(Path.GetFullPath(Path.TrimEndingDirectorySeparator(midsDirectory)))
            ?? throw new EngineException($"{ErrorCodes.E164}: cannot find the files that sit beside the shared dump directory '{midsDirectory}', which is a filesystem root; pass their paths explicitly") { Argument = argument };
    }

    /// <summary>Loads the database every build is computed against from the shared dumps.</summary>
    /// <param name="midsDirectory">The shared-dump directory.</param>
    /// <param name="attribModPath"><c>AttribMod.json</c>, or null for the default beside the shared directory.</param>
    /// <returns>The database.</returns>
    internal static Pipeline.Database LoadDatabase(string midsDirectory, string? attribModPath)
    {
        return new(
            ArchetypeData.LoadAttribMod(AttribModPath(midsDirectory, attribModPath)),
            ArchetypeData.LoadArchetypes(Path.Join(midsDirectory, "archetypes.json")),
            TotalsData.LoadEnumMaps(Path.Join(midsDirectory, "enums.json")),
            TotalsData.LoadEngineConfig(Path.Join(midsDirectory, "config.json")),
            TotalsData.LoadServerData(Path.Join(midsDirectory, "server_data.json")));
    }

    /// <summary>Loads the read-only dumps every build shares. The result is never written to, so callers may keep it and reuse it across builds and threads.</summary>
    /// <param name="midsDirectory">The shared-dump directory.</param>
    /// <param name="attribModPath"><c>AttribMod.json</c>, or null for the default.</param>
    /// <param name="mathsPath"><c>Maths.mhd</c>, or null for the default.</param>
    /// <returns>The shared dumps.</returns>
    internal static SharedDumps LoadShared(string midsDirectory, string? attribModPath = null, string? mathsPath = null)
    {
        ArgumentNullException.ThrowIfNull(midsDirectory);
        return new SharedDumps(
            LoadDatabase(midsDirectory, attribModPath),
            MathTables.Load(MathsPath(midsDirectory, mathsPath)),
            EnhancementData.LoadEnhancementEffects(Path.Join(midsDirectory, "enhancement_effects.json")),
            SetBonusData.LoadSetBonusDb(Path.Join(midsDirectory, "enhancement_sets.json"), Path.Join(midsDirectory, "set_bonus_powers.json")),
            new Lazy<IReadOnlyDictionary<int, AssemblyPower>>(() => AssemblyData.LoadAssemblyPowers(Path.Join(midsDirectory, "assembly_powers.json"))),
            new Lazy<AssemblyEntities>(() => AssemblyData.LoadAssemblyEntities(Path.Join(midsDirectory, "assembly_entities.json"))));
    }

    /// <summary>Runs the phases up to the totals.</summary>
    /// <param name="buildDirectory">The build's dump directory.</param>
    /// <param name="shared">The shared dumps.</param>
    /// <param name="forceLevel">The exemplar level, or null for the dumped configuration.</param>
    /// <returns>The build and what was computed for it.</returns>
    internal static BuiltBuild Build(string buildDirectory, SharedDumps shared, int? forceLevel = null)
    {
        ArgumentNullException.ThrowIfNull(buildDirectory);
        ArgumentNullException.ThrowIfNull(shared);
        Pipeline.Database data = shared.Data;
        MathTables tables = shared.Tables;
        IReadOnlyDictionary<int, EnhancementRecord> enhDb = shared.EnhDb;
        SetBonusDb setDb = shared.SetDb;
        string slotsPath = Path.Join(buildDirectory, "slots.json");
        IReadOnlyList<Power> raw = EffectData.LoadPowersEffects(Path.Join(buildDirectory, "powers_effects.json"));
        IReadOnlyDictionary<int, IReadOnlyList<SlotRef>> slots = EnhancementData.LoadSlotEntries(slotsPath).ToDictionary(entry => entry.BuildIndex, entry => entry.Slots);
        string className = TotalsData.LoadTotals(Path.Join(buildDirectory, "totals.json")).Class;
        int archetypeIndex = data.Classes.NidFromUidClass(className);
        ExpressionContext expression = new()
        {
            PrevHpMax = 0.0,
            ArchetypeDisplayName = data.Classes.Classes[archetypeIndex].DisplayName,
            BuildPowerNames = raw.Select(power => power.FullName).ToHashSet(StringComparer.Ordinal),
            ActivePowerNames = raw.Where(power => power.StatInclude).Select(power => power.FullName).ToHashSet(StringComparer.Ordinal),
            VariableValues = raw.ToLastWinsDictionary(power => power.FullName, power => power.VariableValue),
        };

        string assemblyPath = Path.Join(buildDirectory, "power_assembly.json");
        bool assembled = File.Exists(assemblyPath);
        IReadOnlyList<Power> powers = assembled
            ? Assemble(raw, AssemblyData.LoadBuildPowerAssembly(assemblyPath, slotsPath, raw), slots, shared, archetypeIndex, expression)
            : raw;
        Pipeline.BuildOptions options = new()
        {
            Slots = slots,
            EnhDb = enhDb,
            Tables = tables,
            SetDb = setDb,
            Incarnates = IncarnateData.LoadIncarnates(Path.Join(buildDirectory, "incarnates.json")),
            Expr = assembled ? expression : null,
        };
        Pipeline.Database computeData = forceLevel is { } level ? data with { Config = data.Config with { ForceLevel = level } } : data;
        return new BuiltBuild(className, data, tables, enhDb, slots, raw, powers, Pipeline.ComputeBaseTotals(powers, className, computeData, options));
    }

    private static List<Power> Assemble(
        IReadOnlyList<Power> raw,
        IReadOnlyDictionary<int, BuildPowerAssembly> assembly,
        IReadOnlyDictionary<int, IReadOnlyList<SlotRef>> slots,
        SharedDumps shared,
        int archetypeIndex,
        ExpressionContext expression)
    {
        Power bonus = Accumulator.BuildSetBonusPower(raw, slots, shared.EnhDb, shared.SetDb, 50, disablePve: false);
        Dictionary<int, AssembledEffects> effects = CrossPowerPass.AssembleBuild(
            assembly,
            slots,
            raw.ToLastWinsDictionary(power => power.BuildIndex, power => power.StatInclude),
            new AssemblyDatabase(shared.EnhDb, shared.SetDb, shared.AssemblyPowers.Value, shared.AssemblyEntities.Value),
            archetypeIndex,
            effect => Conditionals.ConditionalsMet(effect, expression),
            bonus.Effects);
        return PowerAssembler.ApplyAssembly(raw, assembly, effects);
    }
}
