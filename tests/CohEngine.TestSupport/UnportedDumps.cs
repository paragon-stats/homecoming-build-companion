namespace CohEngine.TestSupport;

/// <summary>Real build dumps changed to need a feature the engine does not port, so a test can see the coded refusal end to end.</summary>
public static class UnportedDumps
{
    private const string Enhancement = "\"EffectType\": \"Enhancement\"";

    /// <summary>Copies an incarnate dump and makes its first incarnate effect a GrantPower, a delivery path the engine refuses with E20.</summary>
    /// <param name="tree">Where the copy goes.</param>
    /// <param name="midsDirectory">The shared dump directory the build is copied from.</param>
    /// <returns>The copied build directory.</returns>
    public static string IncarnateGrantPower(TempTree tree, string midsDirectory)
    {
        ArgumentNullException.ThrowIfNull(tree);
        string build = tree.CopyFiles(Path.Join(midsDirectory, "builds", "arsenal_dominator_incarnate"), "b");
        string incarnates = Path.Join(build, "incarnates.json");
        string text = File.ReadAllText(incarnates);
        int first = text.IndexOf(Enhancement, StringComparison.Ordinal);
        File.WriteAllText(incarnates, string.Concat(text.AsSpan(0, first), "\"EffectType\": \"GrantPower\"", text.AsSpan(first + Enhancement.Length)));
        return build;
    }
}
