using CohEngine.Core.Data;

namespace CohEngine.Core.Registry;

/// <summary>The shared Mids files a build is read and validated against, handed out one at a time.</summary>
public sealed class SharedFileSet
{
    private readonly string directory;

    private SharedFileSet(string directory)
    {
        this.directory = directory;
    }

    /// <summary>Gets the <c>Maths.mhd</c> the slotting rules read: the one beside the shared directory.</summary>
    internal SharedFile Maths => DumpScoring.MathsPath(directory, given: null);

    /// <summary>Gets a file of the set by its name.</summary>
    /// <param name="file">The file name.</param>
    /// <returns>The file.</returns>
    internal SharedFile this[string file] => Path.Join(directory, file);

    /// <summary>The files of a shared dump directory, so a caller that holds its path passes it as it is.</summary>
    /// <param name="directory">The shared-dump directory.</param>
    public static implicit operator SharedFileSet(string directory)
    {
        return FromString(directory);
    }

    /// <summary>The files of a shared dump directory.</summary>
    /// <param name="directory">The shared-dump directory.</param>
    /// <returns>The set.</returns>
    public static SharedFileSet FromString(string directory)
    {
        ArgumentNullException.ThrowIfNull(directory);
        return new SharedFileSet(directory);
    }
}
