using System.Globalization;

using CohEngine.Core.Damage;

namespace CohEngine.Core.Chain;

/// <summary>Path helpers that print as Python's <c>str(Path(...))</c> does.</summary>
public static class ChainPaths
{
    private static readonly char[] Separators = ['/', '\\'];

    /// <summary>
    /// Normalizes separators to the platform's, dropping empty and <c>.</c> segments and trailing separators, and keeps
    /// the root, so the result names the same place: a leading pair of separators (<c>\\host\share</c>), the separator of
    /// a drive root (<c>C:\</c>), and a device path (<c>\\?\</c>, <c>\\.\</c>), which is kept as typed but for a trailing separator.
    /// </summary>
    /// <param name="path">The path as typed.</param>
    /// <returns>The path as Python prints it.</returns>
    public static string Norm(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        string[] segments = path.Split(Separators);
        string joined = string.Join(Path.DirectorySeparatorChar, segments.Where(segment => segment.Length > 0 && !string.Equals(segment, ".", StringComparison.Ordinal)));
        string separator = Path.DirectorySeparatorChar.ToString();
        return path switch
        {
            [_, _, '?' or '.', _, ..] when IsSeparator(path[0]) && IsSeparator(path[1]) && IsSeparator(path[3]) => Path.TrimEndingDirectorySeparator(path),
            [_, _, _, ..] when IsSeparator(path[0]) && IsSeparator(path[1]) && !IsSeparator(path[2]) => separator + separator + joined,
            _ when segments.Length > 1 && segments[0].Length == 0 => separator + joined,
            [_, ':', _, ..] when char.IsAsciiLetter(path[0]) && joined.Length == 2 => joined + separator,
            _ => joined.Length == 0 ? "." : joined,
        };
    }

    /// <summary>Finds the repository root as <see cref="RepoRoot()"/> does, without failing when there is none.</summary>
    /// <returns>The root, or null.</returns>
    public static string? FindRepoRoot()
    {
        return Climb([AppContext.BaseDirectory, Directory.GetCurrentDirectory()]);
    }

    /// <summary>Finds the repository root, the directory holding <c>strategy/breakpoints.json</c>, from the binary and then the working directory.</summary>
    /// <returns>The root.</returns>
    /// <exception cref="FileNotFoundException">No such directory above either start.</exception>
    public static string RepoRoot()
    {
        return RepoRoot([AppContext.BaseDirectory, Directory.GetCurrentDirectory()]);
    }

    /// <summary>Finds the repository root above any of the given directories.</summary>
    /// <param name="starts">The directories to climb from, in order.</param>
    /// <returns>The root.</returns>
    /// <exception cref="FileNotFoundException">No directory above any start holds <c>strategy/breakpoints.json</c>.</exception>
    internal static string RepoRoot(IEnumerable<string> starts)
    {
        return Climb(starts) ?? throw new FileNotFoundException("strategy/breakpoints.json not found above the binary or the working directory", "strategy/breakpoints.json");
    }

    private static bool IsSeparator(char character)
    {
        return character is '/' or '\\';
    }

    private static string? Climb(IEnumerable<string> starts)
    {
        foreach (string start in starts)
        {
            for (DirectoryInfo? directory = new(start); directory is not null; directory = directory.Parent)
            {
                if (File.Exists(Path.Join(directory.FullName, "strategy", "breakpoints.json")))
                {
                    return directory.FullName;
                }
            }
        }

        return null;
    }
}
