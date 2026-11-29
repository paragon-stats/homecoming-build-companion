using CohEngine.Core.Damage;
using CohEngine.Core.Diagnostics;
using CohEngine.Core.Maths;

using PowerStats = CohEngine.Core.Totals.PowerStatistics.PowerStats;

namespace CohEngine.Core.Chain;

/// <summary>The attack-chain sequencer and planner.</summary>
public static class AttackChains
{
    private static readonly double ArcanaTick = F32.Round(0.132);

    /// <summary>Rounds a raw cast time up to the game's 0.132 s tick, plus one tick.</summary>
    /// <param name="castTime">The raw cast time.</param>
    /// <returns>The arcana cast time.</returns>
    public static double ArcanaCastTime(double castTime)
    {
        return F32.Round(F32.Round(Math.Ceiling(F32.Round(castTime / ArcanaTick)) + 1) * ArcanaTick);
    }

    /// <summary>Searches every subset of the chain attacks and ranks them by affordability, then damage.</summary>
    /// <param name="attacks">The attacks.</param>
    /// <param name="stance">The stance.</param>
    /// <param name="movement">The movement.</param>
    /// <param name="scenario">The scenario.</param>
    /// <param name="budget">The endurance budget.</param>
    /// <param name="limits">The timeline share, other drain, affordable cycles and attack cap; null for the defaults.</param>
    /// <returns>The plan.</returns>
    /// <exception cref="EngineException">E45 when the timeline share is outside (0, 1].</exception>
    public static ChainPlan Plan(
        IEnumerable<ChainAttack> attacks,
        Stance stance,
        Movement movement,
        Scenario scenario,
        EnduranceBudget budget,
        PlanLimits? limits = null)
    {
        ArgumentNullException.ThrowIfNull(attacks);
        ArgumentNullException.ThrowIfNull(movement);
        ArgumentNullException.ThrowIfNull(scenario);
        ArgumentNullException.ThrowIfNull(budget);
        limits ??= new PlanLimits();
        double timelineAvailable = limits.TimelineAvailable;
        double minCycles = limits.MinCycles;
        if (timelineAvailable is not (> 0.0 and <= 1.0))
        {
            throw new EngineException(
                $"{ErrorCodes.E45}: timeline_available is {PyFloat.Repr(timelineAvailable)} but must lie in (0, 1]; pass the timeline share left after non-chain sources");
        }

        (List<(ChainAttack Attack, double Cast)> rows, string[] dropped) = ChainRows(attacks, stance, limits.MaxAttacks);
        double switchTime = movement.SwitchTime;
        double scaled = F32.Round(timelineAvailable);
        Row[] perAttack =
        [
            .. rows.Select(row => new Row(
                row.Attack.FullName,
                row.Attack.Profile.NeedsMeleePosition,
                row.Cast,
                F32.Round(row.Cast + row.Attack.RechargeTime),
                F32.Round(row.Attack.Damage * scenario.TargetsHit(row.Attack.Profile)),
                row.Attack.EndCost,
                row.Attack.TargetResDebuff,
                row.Attack.TargetResDebuffDuration)),
        ];
        List<ChainOption> options = [];
        for (int mask = 1; mask < (1 << perAttack.Length); mask++)
        {
            if (Option(Picked(perAttack, mask), stance, switchTime, scaled, limits.OtherDrainPerSec, budget) is { } option)
            {
                options.Add(option);
            }
        }

        bool Affordable(ChainOption option) => option.TimeToEmpty >= minCycles * F32.Round(option.CycleTime / scaled);
        List<ChainOption> ranked = [.. options.OrderByDescending(Affordable).ThenBy(option => option, Comparer<ChainOption>.Create(Tail))];
        ChainOption? seed = null;
        ChainOption? bestOverall = ranked.Aggregate(seed, (best, option) => best is null || Tail(option, best) < 0 ? option : best);

        return new ChainPlan(
            stance,
            ranked.FirstOrDefault(Affordable),
            ranked.FirstOrDefault(option => option.Sustainable),
            bestOverall,
            ranked,
            dropped);
    }

    /// <summary>Sequences a build's attacks into a rotation and derives its endurance drain.</summary>
    /// <param name="powerStats">The per-power statistics.</param>
    /// <returns>The chain.</returns>
    internal static AttackChain Build(IEnumerable<PowerStats> powerStats)
    {
        ArgumentNullException.ThrowIfNull(powerStats);
        List<PowerStats> attacks = [.. powerStats.Where(stats => stats.IsAttack)];
        if (attacks.Count == 0)
        {
            return new AttackChain([], 0.0, 0.0, 0.0, GapFree: true, 0.0);
        }

        double castSum = F32Sum(attacks.Select(stats => stats.CastTime));
        double endSum = F32Sum(attacks.Select(stats => stats.EndCost));
        double bottleneck = attacks.Max(stats => F32.Round(stats.CastTime + stats.RechargeTime));
        double cycleTime = Math.Max(castSum, bottleneck);
        double gap = F32.Round(cycleTime - castSum);
        string[] rotation = [.. attacks.OrderBy(stats => -stats.RechargeTime).ThenBy(stats => stats.FullName, StringComparer.Ordinal).Select(stats => stats.FullName)];
        double endPerSec = cycleTime > 0.0 ? F32.Round(endSum / cycleTime) : 0.0;
        return new AttackChain(rotation, castSum, cycleTime, gap, gap <= 0.0, endPerSec);
    }

    /// <summary>
    /// The chain attacks the stance allows with their arcana cast times, cut to the <paramref name="maxAttacks"/> with the
    /// best damage per cast second when there are more, then put in sequencing order: melee first, longest recharge first.
    /// </summary>
    private static (List<(ChainAttack Attack, double Cast)> Rows, string[] Dropped) ChainRows(IEnumerable<ChainAttack> attacks, Stance stance, int maxAttacks)
    {
        List<(ChainAttack Attack, double Cast)> rows =
        [
            .. attacks
                .Where(attack => attack.Profile.Role == Role.Chain && !(stance == Stance.Ranged && attack.Profile.NeedsMeleePosition))
                .Select(attack => (attack, ArcanaCastTime(attack.CastTime))),
        ];
        string[] dropped = [];
        if (rows.Count > maxAttacks)
        {
            rows = [.. rows.OrderBy(row => -F32.Round(row.Attack.Damage / row.Cast)).ThenBy(row => row.Attack.FullName, StringComparer.Ordinal)];
            dropped = [.. rows.Skip(maxAttacks).Select(row => row.Attack.FullName)];
            rows = rows[..maxAttacks];
        }

        rows =
        [
            .. rows
                .OrderBy(row => !row.Attack.Profile.NeedsMeleePosition)
                .ThenBy(row => -row.Attack.RechargeTime)
                .ThenBy(row => row.Attack.FullName, StringComparer.Ordinal),
        ];
        return (rows, dropped);
    }

    /// <summary>The rows a subset mask selects, in row order.</summary>
    private static List<Row> Picked(Row[] perAttack, int mask)
    {
        List<Row> picked = [];
        for (int i = 0; i < perAttack.Length; i++)
        {
            if (((mask >> i) & 1) != 0)
            {
                picked.Add(perAttack[i]);
            }
        }

        return picked;
    }

    /// <summary>One subset's option, or null when a hybrid switch it needs never completes.</summary>
    private static ChainOption? Option(List<Row> picked, Stance stance, double switchTime, double scaled, double otherDrainPerSec, EnduranceBudget budget)
    {
        bool mixed = picked.Exists(row => row.Melee) && !picked.TrueForAll(row => row.Melee);
        int switches = stance == Stance.Hybrid && mixed ? 2 : 0;
        if (switches != 0 && double.IsPositiveInfinity(switchTime))
        {
            return null;
        }

        double moveTime = switches != 0 ? F32.Round(switches * switchTime) : 0.0;
        double castSum = F32Sum(picked.Select(row => row.Cast));
        double cycleTime = Math.Max(F32.Round(castSum + moveTime), picked.Max(row => row.Cycle));
        double gap = F32.Round(cycleTime - F32.Round(castSum + moveTime));
        double damage = F32Sum(picked.Select(row => row.Damage));
        double endPerSec = F32.Round(F32.Round(F32Sum(picked.Select(row => row.EndCost)) / cycleTime) * scaled);
        double drain = F32.Round(otherDrainPerSec + endPerSec);
        double net = budget.NetPerSec(drain);
        double period = F32.Round(cycleTime / scaled);
        double resDebuff = F32Sum(picked.Where(row => row.Debuff > 0.0).Select(row => F32.Round(row.Debuff * Math.Min(1.0, F32.Round(row.DebuffDuration / period)))));
        return new ChainOption
        {
            Rotation = [.. picked.Select(row => row.Name)],
            Stance = stance,
            CastSum = castSum,
            Switches = switches,
            MoveTime = moveTime,
            CycleTime = cycleTime,
            Gap = gap,
            GapFree = gap <= 0.0,
            DamagePerCycle = damage,
            Dps = F32.Round(F32.Round(damage / cycleTime) * scaled),
            EndPerSec = endPerSec,
            NetEndPerSec = net,
            TimeToEmpty = budget.TimeToEmpty(drain),
            Sustainable = net >= 0.0,
            ResDebuff = resDebuff,
        };
    }

    private static double F32Sum(IEnumerable<double> values)
    {
        double total = 0.0;
        foreach (double value in values)
        {
            total = F32.Round(total + value);
        }

        return total;
    }

    /// <summary>Orders by score descending, then gap, rotation length and rotation names.</summary>
    private static int Tail(ChainOption left, ChainOption right)
    {
        int result = (-left.Score).CompareTo(-right.Score);
        if (result == 0)
        {
            result = left.Gap.CompareTo(right.Gap);
        }

        if (result == 0)
        {
            result = left.Rotation.Count.CompareTo(right.Rotation.Count);
        }

        for (int i = 0; result == 0 && i < left.Rotation.Count; i++)
        {
            result = string.CompareOrdinal(left.Rotation[i], right.Rotation[i]);
        }

        return result;
    }

    private readonly record struct Row(string Name, bool Melee, double Cast, double Cycle, double Damage, double EndCost, double Debuff, double DebuffDuration);
}
