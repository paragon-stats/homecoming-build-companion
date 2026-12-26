namespace CohEngine.Core.Data;

/// <summary>One reference file a loader reads, so the loader does not depend on where the file is kept.</summary>
public sealed class SharedFile
{
    private readonly string name;

    private SharedFile(string name)
    {
        this.name = name;
    }

    /// <summary>A file on disk, so a caller that holds a path passes it as it is.</summary>
    /// <param name="path">The file's path.</param>
    public static implicit operator SharedFile(string path)
    {
        return FromString(path);
    }

    /// <summary>A file on disk.</summary>
    /// <param name="path">The file's path.</param>
    /// <returns>The file.</returns>
    public static SharedFile FromString(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return new SharedFile(path);
    }

    /// <summary>The file as an error names it.</summary>
    /// <returns>The path.</returns>
    public override string ToString()
    {
        return name;
    }

    /// <summary>Opens the file for reading.</summary>
    /// <returns>The stream; the caller disposes it.</returns>
    internal Stream Open()
    {
        return File.OpenRead(name);
    }
}
