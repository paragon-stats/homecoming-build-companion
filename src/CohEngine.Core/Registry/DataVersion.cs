using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

using CohEngine.Core.Data;

namespace CohEngine.Core.Registry;

/// <summary>
/// Identifies the data an answer was computed from: a SHA-256 over the files it read. A directory counts as its own
/// files, in ordinal name order, each as its name and its content hash. A file is hashed again only when its length or
/// last-write time changes, so the value always describes the files as they are now.
/// </summary>
public static class DataVersion
{
    /// <summary>The value when an answer read no data files, so it is never mistaken for a hash.</summary>
    public const string Unknown = "unknown";

    private static readonly ConcurrentDictionary<string, (long Length, long Ticks, string Hash)> Cache = new(StringComparer.Ordinal);

    /// <summary>Gets how many times each file's content was read for hashing, by full path.</summary>
    internal static ConcurrentDictionary<string, int> Reads { get; } = new(StringComparer.Ordinal);

    /// <summary>Hashes the directories and files an answer was computed from, in the order given.</summary>
    /// <param name="paths">Existing directories (their own files, not subdirectories) and files.</param>
    /// <returns><c>sha256:</c> and 64 lowercase hex digits, or <see cref="Unknown"/> when no path is given.</returns>
    public static string Of(params string[] paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        return paths.Length == 0 ? Unknown : Combine(paths.Select(HashOf));
    }

    /// <summary>Hashes what the checks of a <c>.mbd</c> read: the build file, the shared files, and for the slotting rules <c>Maths.mhd</c>.</summary>
    /// <param name="build">The <c>.mbd</c> file.</param>
    /// <param name="sharedFiles">The shared files it was checked against.</param>
    /// <param name="checks">The checks that ran.</param>
    /// <returns>The value <see cref="Of(string[])"/> gives for the same files on disk.</returns>
    public static string Of(string build, SharedFileSet sharedFiles, ValidateChecks checks)
    {
        ArgumentNullException.ThrowIfNull(sharedFiles);
        IEnumerable<string> hashes = [HashOf(build), HashOf(sharedFiles.All())];
        return Combine(checks.HasFlag(ValidateChecks.Slotting) ? hashes.Append(HashOf([sharedFiles.Maths])) : hashes);
    }

    private static string Combine(IEnumerable<string> hashes)
    {
        return "sha256:" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', hashes))));
    }

    private static string HashOf(string path)
    {
        return HashOf(Directory.Exists(path) ? SharedFileSet.FromString(path).All() : [path]);
    }

    private static string HashOf(IReadOnlyList<SharedFile> files)
    {
        using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (SharedFile file in files)
        {
            byte[] name = Encoding.UTF8.GetBytes(file.FileName);
            hash.AppendData(BitConverter.GetBytes(name.Length));
            hash.AppendData(name);
            hash.AppendData(Encoding.ASCII.GetBytes(ContentHash(file)));
        }

        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }

    private static string ContentHash(SharedFile file)
    {
        if (file.DiskPath is { } path)
        {
            return FileHash(Path.GetFullPath(path));
        }

        using Stream content = file.Open();
        return Convert.ToHexStringLower(SHA256.HashData(content));
    }

    private static string FileHash(string file)
    {
        FileInfo info = new(file);
        long ticks = info.LastWriteTimeUtc.Ticks;
        if (Cache.TryGetValue(file, out (long Length, long Ticks, string Hash) known) && known.Length == info.Length && known.Ticks == ticks)
        {
            return known.Hash;
        }

        Reads.AddOrUpdate(file, 1, (_, count) => count + 1);
        string hash = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(file)));
        Cache[file] = (info.Length, ticks, hash);
        return hash;
    }
}
