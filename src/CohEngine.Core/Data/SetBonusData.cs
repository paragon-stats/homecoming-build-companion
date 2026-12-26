namespace CohEngine.Core.Data;

/// <summary>Loaders for <c>enhancement_sets.json</c> and <c>set_bonus_powers.json</c>.</summary>
public static class SetBonusData
{
    /// <summary>Parses <c>enhancement_sets.json</c>, keyed by set index.</summary>
    /// <param name="file">The file to read.</param>
    /// <returns>The sets by index.</returns>
    public static IReadOnlyDictionary<int, EnhancementSetDef> LoadEnhancementSets(SharedFile file)
    {
        return Json.Load(file, SetBonusJsonContext.Default.IReadOnlyListEnhancementSetDef).ToLastWinsDictionary(set => set.Nid);
    }

    /// <summary>Parses <c>set_bonus_powers.json</c>, keyed by global power id.</summary>
    /// <param name="file">The file to read.</param>
    /// <returns>The powers by id.</returns>
    public static IReadOnlyDictionary<int, SetBonusPower> LoadSetBonusPowers(SharedFile file)
    {
        return Json.Load(file, SetBonusJsonContext.Default.IReadOnlyListSetBonusPower).ToLastWinsDictionary(
            power => power.PowerId,
            power =>
            {
                // Mids marks every effect of a set-bonus power named for Slow as a debuff.
                string mode = power.FullName[(power.FullName.LastIndexOf('.') + 1)..].Contains("Slow", StringComparison.Ordinal) ? "Debuff" : "Normal";
                return power with { Effects = [.. power.Effects.Select(effect => effect with { BuffMode = mode })] };
            });
    }

    /// <summary>Loads the set definitions and the referenced bonus powers together.</summary>
    /// <param name="sets">The <c>enhancement_sets.json</c> file.</param>
    /// <param name="powers">The <c>set_bonus_powers.json</c> file.</param>
    /// <returns>The set-bonus database.</returns>
    public static SetBonusDb LoadSetBonusDb(SharedFile sets, SharedFile powers)
    {
        return new SetBonusDb(LoadEnhancementSets(sets), LoadSetBonusPowers(powers));
    }
}
