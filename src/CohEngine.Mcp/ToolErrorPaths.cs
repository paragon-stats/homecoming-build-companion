using System.Globalization;
using System.Text.RegularExpressions;

namespace CohEngine.Mcp;

/// <summary>
/// Keeps the server's own paths out of a tool error (MCP rule 5). The paths the server knows are replaced first, as
/// whole strings, longest first, in either separator and, on Windows, in any letter case: each client argument in its
/// resolved form becomes the client's own spelling, and the server's repository and any path inside it become
/// <c>the server's</c> and the path inside it. Any other absolute path is then taken to run from its drive letter or
/// leading separator to the next quote, semicolon, closing parenthesis or end of sentence, and only its last segment is
/// kept, so a path with spaces in it is removed whole. The code and the fix are left as they are.
/// </summary>
internal static class ToolErrorPaths
{
    // What may follow a known path: a separator, white space, a quote, a delimiter, sentence punctuation, or the end.
    private const string KnownEnd = @"(?=$|[\\/\s'"";,()]|[.:](?:\s|$))";

    // The path inside the server's repository: its directory names hold no space.
    private const string ServerTail = @"(?:[\\/][^\s\\/;,'""()]+)*";

    private const string OtherPath = @"(?<![\w/\\.])(?:[A-Za-z]:[\\/]|\\\\(?=\S)|/(?=[^\s/]))(?:(?![.:](?:\s|$))[^'"";)\r\n])*";

    private static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(1);

    /// <summary>Replaces the paths in a tool error that the client did not supply.</summary>
    /// <param name="message">The coded message.</param>
    /// <param name="clientPaths">The client's own path arguments; null for one it left out.</param>
    /// <param name="serverRoot">The server's repository, or null when it has none.</param>
    /// <returns>The message with every other absolute path described.</returns>
    public static string Scrub(string message, IReadOnlyList<string?> clientPaths, string? serverRoot)
    {
        Known[] known =
        [
            .. clientPaths.OfType<string>().Where(client => client.Length != 0)
                .Select(client => new Known(Resolved(client), Path.TrimEndingDirectorySeparator(client), Server: false))
                .Concat(serverRoot is null ? [] : [new Known(Resolved(serverRoot), string.Empty, Server: true)])
                .OrderByDescending(path => path.Path.Length),
        ];
        IEnumerable<string> alternatives = known.Select((path, index) => $"(?<k{index.ToString(CultureInfo.InvariantCulture)}>{Literal(path.Path)}{(path.Server ? ServerTail : string.Empty)}{KnownEnd})");
        RegexOptions options = RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture | (OperatingSystem.IsWindows() ? RegexOptions.IgnoreCase : RegexOptions.None);
        Regex paths = new(string.Join('|', alternatives.Append($"(?<other>{OtherPath})")), options, MatchTimeout);
        return paths.Replace(message, match => Describe(match, known));
    }

    private static string Resolved(string path)
    {
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
    }

    /// <summary>A pattern for the path as written, either separator matching either.</summary>
    private static string Literal(string path)
    {
        return string.Concat(path.Select(character => character is '/' or '\\' ? @"[\\/]" : Regex.Escape(character.ToString())));
    }

    private static string Describe(Match match, Known[] known)
    {
        int index = Enumerable.Range(0, known.Length).FirstOrDefault(candidate => match.Groups["k" + candidate.ToString(CultureInfo.InvariantCulture)].Success, -1);
        if (index < 0)
        {
            // Sentence white space before the terminator is not part of the path.
            string path = match.Value.TrimEnd();
            string name = Path.GetFileName(Path.TrimEndingDirectorySeparator(path));
            return (name.Length == 0 ? "a server path" : name) + match.Value[path.Length..];
        }

        if (!known[index].Server)
        {
            return known[index].Spelling;
        }

        // Sentence punctuation after a path is not part of it.
        string tail = match.Value[known[index].Path.Length..];
        string inside = tail.TrimEnd('.', ':');
        string named = inside.TrimStart('/', '\\').Replace('\\', '/');
        return "the server's " + (named.Length == 0 ? "repository" : named) + tail[inside.Length..];
    }

    /// <summary>A path the server knows.</summary>
    /// <param name="Path">The path, resolved, with no trailing separator.</param>
    /// <param name="Spelling">What a client path is replaced by: the client's own spelling.</param>
    /// <param name="Server">Whether it is the server's repository, described rather than spelled.</param>
    private sealed record Known(string Path, string Spelling, bool Server);
}
