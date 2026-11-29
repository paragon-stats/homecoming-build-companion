using System.Text.RegularExpressions;

namespace CohEngine.Mcp;

/// <summary>
/// Keeps the server's own paths out of a tool error (MCP rule 5). Every absolute path in the message that is not one of
/// the client's own argument values is replaced by a stable description: under a client argument, that argument as the
/// client wrote it and the rest of the path; under the server's repository, <c>the server's</c> and the path inside it;
/// anywhere else, the file name alone. The code and the fix are left as they are.
/// </summary>
internal static partial class ToolErrorPaths
{
    // shortcut: a path is taken to end at white space, so a path with a space in it keeps the part after the space; a
    // quote-aware reading of the message is the upgrade if a server path with spaces ever reaches a tool error.
    [GeneratedRegex(@"(?<![\w/\\.])(?:[A-Za-z]:[\\/]|\\\\(?=\S)|/(?=[^\s/]))[^\s;,'""()]*", RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
    private static partial Regex AbsolutePath { get; }

    /// <summary>Replaces the paths in a tool error that the client did not supply.</summary>
    /// <param name="message">The coded message.</param>
    /// <param name="clientPaths">The client's own path arguments; null for one it left out.</param>
    /// <param name="serverRoot">The server's repository, or null when it has none.</param>
    /// <returns>The message with every other absolute path described.</returns>
    public static string Scrub(string message, IReadOnlyList<string?> clientPaths, string? serverRoot)
    {
        return AbsolutePath.Replace(message, match => Describe(match.Value, clientPaths, serverRoot));
    }

    private static string Describe(string found, IReadOnlyList<string?> clientPaths, string? serverRoot)
    {
        // Sentence punctuation after a path is not part of it.
        string path = found.TrimEnd('.', ':');
        string after = found[path.Length..];
        foreach (string client in clientPaths.OfType<string>().Where(client => client.Length != 0))
        {
            if (string.Equals(path, client, StringComparison.Ordinal))
            {
                return found;
            }

            if (Inside(path, Path.GetFullPath(client)) is { } rest)
            {
                return client + rest + after;
            }
        }

        if (serverRoot is not null && Inside(path, serverRoot) is { } inside)
        {
            return "the server's " + (inside.Length == 0 ? "repository" : inside.TrimStart('/', '\\').Replace('\\', '/')) + after;
        }

        string name = Path.GetFileName(Path.TrimEndingDirectorySeparator(path));
        return (name.Length == 0 ? "a server path" : name) + after;
    }

    /// <summary>The part of <paramref name="path"/> after <paramref name="directory"/>, or null when it is not inside it.</summary>
    private static string? Inside(string path, string directory)
    {
        string root = Path.TrimEndingDirectorySeparator(directory);
        bool under = path.StartsWith(root, StringComparison.OrdinalIgnoreCase)
            && (path.Length == root.Length || path[root.Length] is '/' or '\\');
        return under ? path[root.Length..] : null;
    }
}
