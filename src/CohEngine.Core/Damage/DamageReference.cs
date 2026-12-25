using System.Globalization;
using System.Text.Json;

using CohEngine.Core.Chain;
using CohEngine.Core.Diagnostics;
using CohEngine.Core.Maths;

namespace CohEngine.Core.Damage;

/// <summary>Reads the damage inputs Mids computed, standing in for the unported damage port.</summary>
public static class DamageReference
{
    /// <summary>The dump files the damage references are read from, in the order they are read.</summary>
    internal static readonly IReadOnlyList<string> Files = ["enhanced_powers.json", "powers_effects.json"];

    private static readonly string[] CoreTypes = ["Smashing", "Lethal", "Fire", "Cold", "Energy", "Negative", "Toxic", "Psionic"];

    /// <summary>Loads a Mids dump build directory into per-power damage references.</summary>
    /// <param name="buildDir">The directory holding <c>enhanced_powers.json</c> and <c>powers_effects.json</c>.</param>
    /// <returns>The references by power full name, in dump order.</returns>
    /// <exception cref="EngineException">E40 to E43 as the Python port raises them.</exception>
    public static IReadOnlyDictionary<string, PowerDamageRef> LoadDamageRefs(string buildDir)
    {
        string? missing = Files.FirstOrDefault(file => !File.Exists(Path.Join(buildDir, file)));
        if (missing is not null)
        {
            throw new EngineException($"{ErrorCodes.E40}: {Path.Join(buildDir, missing)} not found; point build_dir at a Mids dump build directory");
        }

        Dictionary<int, JsonElement> enhanced = ByBuildIndex(Path.Join(buildDir, Files[0]));
        Dictionary<int, JsonElement> structural = ByBuildIndex(Path.Join(buildDir, Files[1]));
        if (!enhanced.Keys.ToHashSet().SetEquals(structural.Keys))
        {
            string onlyEnhanced = IntList(enhanced.Keys.Except(structural.Keys));
            string onlyStructural = IntList(structural.Keys.Except(enhanced.Keys));
            throw new EngineException(
                $"{ErrorCodes.E41}: BuildIndex differs between dump files (only in enhanced_powers.json: {onlyEnhanced}; "
                + $"only in powers_effects.json: {onlyStructural}); re-dump both files from the same build");
        }

        Dictionary<string, PowerDamageRef> refs = new(StringComparer.Ordinal);
        foreach ((int index, JsonElement power) in enhanced)
        {
            JsonElement record = structural[index];
            string name = record.ReqStr("FullName");
            (double buff, double buffDuration, double debuff, double debuffDuration) = Fold(name, power.ReqItems("Effects"), record.ReqItems("Effects"));
            refs[name] = new PowerDamageRef(
                name,
                F32.Round(power.ReqNum("DamagePerActivation")),
                F32.Round(power.ReqNum("CastTime")),
                F32.Round(power.ReqNum("RechargeTime")),
                F32.Round(power.ReqNum("EndCost")),
                F32.Round(record.ReqNum("ActivatePeriod")),
                record.ReqStr("PowerType"),
                record.Req("StatInclude").GetBoolean(),
                buff,
                buffDuration,
                debuff,
                debuffDuration);
        }

        return refs;
    }

    private static string IntList(IEnumerable<int> values)
    {
        return "[" + string.Join(", ", values.Order().Select(value => value.ToString(CultureInfo.InvariantCulture))) + "]";
    }

    private static Dictionary<int, JsonElement> ByBuildIndex(string path)
    {
        Dictionary<int, JsonElement> result = [];
        foreach (JsonElement power in CanonicalJson.ReadJson(path, ErrorCodes.E43).EnumerateArray())
        {
            result[power.Req("BuildIndex").GetInt32()] = power;
        }

        return result;
    }

    private static (double Buff, double BuffDuration, double Debuff, double DebuffDuration) Fold(string fullName, IReadOnlyList<JsonElement> enhanced, IReadOnlyList<JsonElement> structural)
    {
        Dictionary<int, JsonElement> byIndex = [];
        foreach (JsonElement effect in enhanced)
        {
            byIndex[effect.Req("Index").GetInt32()] = effect;
        }

        Dictionary<string, (double Mag, double Duration)> buff = [];
        Dictionary<string, (double Mag, double Duration)> debuff = [];
        SumByType(fullName, byIndex, structural, buff, debuff);
        (double buffMag, double buffDuration) = buff.Values.FirstOrDefault();
        foreach ((double mag, double duration) in buff.Values)
        {
            // The largest magnitude, and on a tie the longest duration.
            if ((mag, duration).CompareTo((buffMag, buffDuration)) > 0)
            {
                (buffMag, buffDuration) = (mag, duration);
            }
        }

        (double debuffMag, double debuffDuration) = debuff.Count == CoreTypes.Length ? SharedDebuff(debuff) : (0.0, 0.0);
        return (buffMag, buffDuration, debuffMag, debuffDuration);
    }

    /// <summary>Sums each core damage type's self damage buffs and target -Res, keeping the longest duration.</summary>
    private static void SumByType(
        string fullName,
        Dictionary<int, JsonElement> byIndex,
        IReadOnlyList<JsonElement> structural,
        Dictionary<string, (double Mag, double Duration)> buff,
        Dictionary<string, (double Mag, double Duration)> debuff)
    {
        foreach (JsonElement effect in structural)
        {
            string kind = effect.ReqStr("EffectType");
            string who = effect.ReqStr("ToWho");
            string damageType = effect.ReqStr("DamageType");
            bool isBuff = string.Equals(kind, "DamageBuff", StringComparison.Ordinal) && string.Equals(who, "Self", StringComparison.Ordinal);
            bool isDebuff = string.Equals(kind, "Resistance", StringComparison.Ordinal) && string.Equals(who, "Target", StringComparison.Ordinal);
            if (!CoreTypes.Contains(damageType) || !(isBuff || isDebuff))
            {
                continue;
            }

            int index = effect.Req("Index").GetInt32();
            if (!byIndex.TryGetValue(index, out JsonElement match))
            {
                throw new EngineException(
                    $"{ErrorCodes.E42}: {fullName} effect Index {index.ToString(CultureInfo.InvariantCulture)} ({kind} {damageType}) is in powers_effects.json "
                    + "but not enhanced_powers.json; re-dump both files from the same build");
            }

            double mag = F32.Round(match.ReqNum("Math_Mag"));
            double duration = F32.Round(match.ReqNum("Math_Duration"));
            Dictionary<string, (double Mag, double Duration)> table = isBuff ? buff : debuff;
            (double oldMag, double oldDuration) = table.GetValueOrDefault(damageType);
            table[damageType] = (oldMag + mag, Math.Max(oldDuration, duration));
        }
    }

    /// <summary>The largest summed magnitude over the core types, as a positive -Res amount, with its duration.</summary>
    private static (double Mag, double Duration) SharedDebuff(Dictionary<string, (double Mag, double Duration)> debuff)
    {
        (double Mag, double Duration) best = debuff.Values.First();
        foreach ((double Mag, double Duration) candidate in debuff.Values.Where(candidate => candidate.Mag > best.Mag))
        {
            best = candidate;
        }

        return (Math.Max(0.0, -best.Mag), best.Duration);
    }
}
