namespace CohEngine.Core.Data;

/// <summary>Loader for <c>levels.json</c>.</summary>
public static class LevelData
{
    /// <summary>Parses <c>levels.json</c>.</summary>
    /// <param name="file">The file to read.</param>
    /// <returns>The schedule.</returns>
    public static LevelSchedule LoadLevelSchedule(SharedFile file)
    {
        LevelsFile raw = Json.Load(file, LevelsJsonContext.Default.LevelsFile);
        return new LevelSchedule(
            raw.SlotGrantLevels.ToLastWinsDictionary(entry => entry.LevelIndex, entry => entry.Slots),
            [.. raw.PowerPickLevels.Select(entry => entry.LevelIndex)]);
    }
}
