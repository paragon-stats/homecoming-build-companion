namespace CohEngine.Core.Data;

/// <summary>One reference file a loader reads, so the loader does not depend on where the file is kept.</summary>
public sealed class SharedFile
{
    private readonly string name;
    private readonly bool builtIn;

    private SharedFile(string name, bool builtIn)
    {
        this.name = name;
        this.builtIn = builtIn;
    }

    /// <summary>Gets the file name without its directory.</summary>
    internal string FileName => Path.GetFileName(name);

    /// <summary>Gets the path of a file on disk, or null for a file built into the assembly.</summary>
    internal string? DiskPath => builtIn ? null : name;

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
        return new SharedFile(path, builtIn: false);
    }

    /// <summary>The file as an error names it.</summary>
    /// <returns>The path, or the name of a built-in file.</returns>
    public override string ToString()
    {
        return name;
    }

    /// <summary>A file built into the assembly.</summary>
    /// <param name="file">The file name.</param>
    /// <returns>The file.</returns>
    internal static SharedFile BuiltIn(string file)
    {
        return new SharedFile(file, builtIn: true);
    }

    /// <summary>Opens the file for reading.</summary>
    /// <returns>The stream; the caller disposes it.</returns>
    internal Stream Open()
    {
        return builtIn ? typeof(SharedFile).Assembly.GetManifestResourceStream(name)! : File.OpenRead(name);
    }
}
