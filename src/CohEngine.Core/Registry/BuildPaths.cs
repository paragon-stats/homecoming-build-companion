using CohEngine.Core.Diagnostics;

namespace CohEngine.Core.Registry;

/// <summary>
/// The checks every command and MCP tool makes on the build and shared-dump paths it was given, before it reads a file,
/// so a bad path is worded one way everywhere and names the argument and the path the user gave.
/// </summary>
public static class BuildPaths
{
    /// <summary>The shared dump files a <c>.mbd</c> is read and validated against: the build-file reader's tables, then the validation rules'.</summary>
    public static readonly IReadOnlyList<string> MbdSharedFiles =
    [
        "enhancements.json", "enhancement_sets.json", "archetypes.json", "powers.json", "version.json",
        "set_bonus_powers.json", "levels.json", "server_data.json", "enhancement_effects.json",
    ];

    /// <summary>Whether a path names a <c>.mbd</c> build file, in any letter case.</summary>
    /// <param name="path">The build path.</param>
    /// <returns>True for a <c>.mbd</c> file.</returns>
    public static bool IsMbd(string path)
    {
        return string.Equals(Path.GetExtension(path), ".mbd", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Requires a build that exists: a <c>.mbd</c> file, or a Mids dump directory.</summary>
    /// <param name="path">The build path.</param>
    /// <param name="argument">The argument it came from, as the user typed its name.</param>
    /// <exception cref="EngineException">E164: it does not exist.</exception>
    public static void RequireBuild(string path, string argument)
    {
        if (IsMbd(path))
        {
            RequireFile(path, argument);
        }
        else
        {
            RequireDirectory(path, argument);
        }
    }

    /// <summary>Requires a Mids dump directory: a <c>.mbd</c> file carries no power effects, so nothing can be computed from it.</summary>
    /// <param name="path">The build path.</param>
    /// <param name="argument">The argument it came from.</param>
    /// <exception cref="EngineException">E180: it is a <c>.mbd</c> file; E164: it does not exist.</exception>
    public static void RequireDump(string path, string argument)
    {
        if (IsMbd(path))
        {
            throw new EngineException($"{ErrorCodes.E180}: {argument} '{path}' is a .mbd file, which holds no power effects; give the build's Mids dump directory") { Argument = argument };
        }

        RequireDirectory(path, argument);
    }

    /// <summary>Requires a directory that exists.</summary>
    /// <param name="path">The path.</param>
    /// <param name="argument">The argument it came from.</param>
    /// <exception cref="EngineException">E164: it is blank or does not exist.</exception>
    public static void RequireDirectory(string path, string argument)
    {
        if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
        {
            throw new EngineException($"{ErrorCodes.E164}: {argument} '{path}' does not exist; give an existing directory") { Argument = argument };
        }
    }

    /// <summary>Requires a file that exists, when one was named.</summary>
    /// <param name="path">The path, or null when the argument was left out.</param>
    /// <param name="argument">The argument it came from.</param>
    /// <exception cref="EngineException">E164: it does not exist, or is a directory.</exception>
    public static void RequireFile(string? path, string argument)
    {
        if (path is null || File.Exists(path))
        {
            return;
        }

        string message = Directory.Exists(path)
            ? $"{ErrorCodes.E164}: {argument} '{path}' is a directory, not a file; give the file itself"
            : $"{ErrorCodes.E164}: {argument} '{path}' does not exist; give an existing file";
        throw new EngineException(message) { Argument = argument };
    }

    /// <summary>
    /// The shared dump directory: the one given, which must exist, or two levels above the build. A derived directory
    /// must exist, and for a <c>.mbd</c>, which sits beside no dump of its own, must hold every file in <see cref="MbdSharedFiles"/>.
    /// A build at or next to the filesystem root has no default, and the refusal names the shared dump directory's own
    /// argument, which every command and tool takes. A shared dump directory at a root is accepted.
    /// </summary>
    /// <param name="given">The directory the user named, or null.</param>
    /// <param name="buildPath">The build path.</param>
    /// <param name="argument">The argument that names the shared dump directory, for the fix.</param>
    /// <returns>The directory.</returns>
    /// <exception cref="EngineException">E164: the directory does not exist, or the build has no default; E72: the default for a <c>.mbd</c> holds no dumps.</exception>
    public static string MidsDirectory(string? given, string buildPath, string argument)
    {
        if (given is not null)
        {
            RequireDirectory(given, argument);
            return given;
        }

        // A build at or next to the filesystem root has nothing two levels above it to default to.
        if ((ParentOf(buildPath) is { } parent ? ParentOf(parent) : null) is null)
        {
            throw new EngineException($"{ErrorCodes.E164}: cannot derive the shared dump directory from '{buildPath}', which is at or next to the filesystem root; pass {argument} <dir> with the shared dumps") { Argument = argument };
        }

        string derived = DumpScoring.DefaultMidsDirectory(buildPath);
        string? missing = IsMbd(buildPath) ? MbdSharedFiles.FirstOrDefault(file => !File.Exists(Path.Join(derived, file))) : null;
        if (missing is not null)
        {
            throw DefaultHoldsNoDumps(derived, buildPath, argument, missing);
        }

        return Directory.Exists(derived)
            ? derived
            : throw new EngineException($"{ErrorCodes.E164}: the default shared dump directory {derived}, two levels above {buildPath}, does not exist; pass {argument} <dir> with the shared dumps") { Argument = argument };
    }

    /// <summary>
    /// The shared dump directory <c>validate</c> and <c>ask</c> validate a build against: <see cref="MidsDirectory"/>, and
    /// for a dump directory with no directory given, a default that holds none of <see cref="MbdSharedFiles"/> is refused
    /// as a <c>.mbd</c>'s is, naming the default and the argument, rather than failing later on its first missing file.
    /// </summary>
    /// <param name="given">The directory the user named, or null.</param>
    /// <param name="buildPath">The build path.</param>
    /// <param name="argument">The argument that names the shared dump directory, for the fix.</param>
    /// <returns>The directory.</returns>
    /// <exception cref="EngineException">As <see cref="MidsDirectory"/>; E72: the default for a dump directory holds no shared dumps.</exception>
    public static string ValidationMidsDirectory(string? given, string buildPath, string argument)
    {
        string shared = MidsDirectory(given, buildPath, argument);
        return given is null && !IsMbd(buildPath) && MbdSharedFiles.All(file => !File.Exists(Path.Join(shared, file)))
            ? throw DefaultHoldsNoDumps(shared, buildPath, argument, MbdSharedFiles[0])
            : shared;
    }

    private static EngineException DefaultHoldsNoDumps(string derived, string buildPath, string argument, string missing)
    {
        return new EngineException($"{ErrorCodes.E72}: cannot read the default shared dump directory {derived}, two levels above {buildPath}, which holds no {missing}; pass {argument} <dir> with the shared dumps") { Argument = argument, Expected = missing };
    }

    // A directory's parent, or null for a filesystem root.
    private static string? ParentOf(string directory)
    {
        return Path.GetDirectoryName(Path.GetFullPath(Path.TrimEndingDirectorySeparator(directory)));
    }
}
