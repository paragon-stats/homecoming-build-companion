using System.Security;
using System.Text;

namespace CohEngine.Mcp;

/// <summary>
/// Keeps the server's own paths out of a tool error (MCP rule 5). It reads the message one character at a time, with no
/// regular expression, so no message or argument can make it time out or throw.
/// <para>
/// First the paths the server knows are replaced as whole strings, longest first, in either separator and, on Windows,
/// in any letter case. A fully qualified client argument, resolved, becomes the client's own spelling; one the system
/// cannot resolve is matched as typed. A client argument that starts at a root but is not fully qualified, such as
/// <c>\data\b</c>, is matched as typed and never resolved, because resolving it would use the server's working
/// directory; a relative one is not matched at all, and the message shows it as the client typed it. The server's
/// repository and any path inside it become <c>the server's</c> and the path inside it.
/// </para>
/// <para>
/// Then any other absolute path is cut to its last segment. A path starts at a drive root (<c>C:\</c>), a leading
/// <c>\\</c>, or a <c>\</c> or <c>/</c> followed by a name, after a character that is not a letter, digit, underscore,
/// separator or dot. It counts as a path only with two segments or more after its root; one segment, such as
/// <c>/usr</c> or <c>a:\b</c>, is left as it is. A path after a quote ends at the closing quote, so spaces inside it
/// are part of it. Any other path ends at the first quote, comma, closing parenthesis or line break, at a full stop or
/// colon followed by white space or the end, or at white space once its last segment has an extension, or when no
/// separator follows the white space before one of those delimiters. A semicolon always ends a path, so the fix after
/// the last semicolon is never removed, and the leading code holds no path.
/// </para>
/// </summary>
internal static class ToolErrorPaths
{
    private const string Delimiters = "'\";,)\r\n";

    // A name inside the server's repository holds none of these; its directory names hold no space.
    private const string TailStops = "\\/;,'\"()";

    // Besides white space and the separators, what may follow a known path.
    private const string KnownEnds = "'\";,()";

    private static readonly char[] Separators = ['/', '\\'];

    /// <summary>Replaces the paths in a tool error that the client did not supply.</summary>
    /// <param name="message">The coded message.</param>
    /// <param name="clientPaths">The client's own path arguments; null for one it left out.</param>
    /// <param name="serverRoot">The server's repository, or null when it has none.</param>
    /// <returns>The message with every other absolute path described.</returns>
    public static string Scrub(string message, IReadOnlyList<string?> clientPaths, string? serverRoot)
    {
        Known[] known =
        [
            .. clientPaths.OfType<string>().Where(client => RootLength(client, 0, client.Length) > 0)
                .Select(client => new Known(Path.IsPathFullyQualified(client) ? Resolved(client) : Path.TrimEndingDirectorySeparator(client), Path.TrimEndingDirectorySeparator(client), Server: false))
                .Concat(serverRoot is null ? [] : [new Known(Resolved(serverRoot), string.Empty, Server: true)])
                .OrderByDescending(path => path.Path.Length),
        ];
        StringBuilder text = new(message.Length);
        int gap = 0;
        foreach ((int start, int end, string replacement) in KnownHits(message, known))
        {
            text.Append(Unknown(message, gap, start)).Append(replacement);
            gap = end;
        }

        return text.Append(Unknown(message, gap, message.Length)).ToString();
    }

    private static string Resolved(string path)
    {
        try
        {
            return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException or SecurityException)
        {
            // A NUL, a path longer than the system allows, or one it otherwise refuses is matched as the client typed it.
            return Path.TrimEndingDirectorySeparator(path);
        }
    }

    /// <summary>The known paths in the message, left to right, each with its replacement.</summary>
    private static List<(int Start, int End, string Replacement)> KnownHits(string message, Known[] known)
    {
        List<(int Start, int End, string Replacement)> hits = [];
        int index = 0;
        while (index < message.Length)
        {
            (int End, string Replacement)? hit = known.Select(path => KnownAt(message, index, path)).FirstOrDefault(found => found is not null);
            if (hit is { } found)
            {
                hits.Add((index, found.End, found.Replacement));
            }

            index = hit?.End ?? index + 1;
        }

        return hits;
    }

    private static (int End, string Replacement)? KnownAt(string message, int index, Known path)
    {
        int end = index + path.Path.Length;
        if (end > message.Length || !Same(message.AsSpan(index, path.Path.Length), path.Path))
        {
            return null;
        }

        if (!path.Server)
        {
            return EndsKnown(message, end) ? (end, path.Spelling) : null;
        }

        int tailEnd = TailEnd(message, end);
        return EndsKnown(message, tailEnd) ? (tailEnd, Inside(message[end..tailEnd])) : null;
    }

    /// <summary>Whether a span is the path, either separator matching either and, on Windows, in any letter case.</summary>
    private static bool Same(ReadOnlySpan<char> span, string path)
    {
        for (int i = 0; i < span.Length; i++)
        {
            if (!SameCharacter(span[i], path[i]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool SameCharacter(char left, char right)
    {
        if (IsSeparator(left) || IsSeparator(right))
        {
            return IsSeparator(left) && IsSeparator(right);
        }

        return OperatingSystem.IsWindows() ? char.ToUpperInvariant(left) == char.ToUpperInvariant(right) : left == right;
    }

    /// <summary>Whether a known path may end here: at a separator, white space, a quote, a delimiter, sentence punctuation, or the end.</summary>
    private static bool EndsKnown(string message, int end)
    {
        if (end == message.Length || IsSentenceEnd(message, end, message.Length))
        {
            return true;
        }

        char next = message[end];
        return IsSeparator(next) || char.IsWhiteSpace(next) || KnownEnds.Contains(next, StringComparison.Ordinal);
    }

    /// <summary>The end of the path inside the server's repository that follows its root, if any.</summary>
    private static int TailEnd(string message, int from)
    {
        int end = from;
        while (end + 1 < message.Length && IsSeparator(message[end]) && IsTailCharacter(message[end + 1]))
        {
            end += 2;
            while (end < message.Length && IsTailCharacter(message[end]))
            {
                end++;
            }
        }

        return end;
    }

    private static bool IsTailCharacter(char character)
    {
        return !char.IsWhiteSpace(character) && !TailStops.Contains(character, StringComparison.Ordinal);
    }

    /// <summary>A path in the server's repository, named inside it; sentence punctuation after it is not part of it.</summary>
    private static string Inside(string tail)
    {
        string inside = tail.TrimEnd('.', ':');
        string named = inside.TrimStart('/', '\\').Replace('\\', '/');
        return "the server's " + (named.Length == 0 ? "repository" : named) + tail[inside.Length..];
    }

    /// <summary>Text between known paths, with each other absolute path cut to its last segment.</summary>
    private static string Unknown(string message, int start, int end)
    {
        StringBuilder text = new(end - start);
        int index = start;
        while (index < end)
        {
            int stop = UnknownEnd(message, index, end);
            int next = Math.Max(stop, index + 1);
            text.Append(stop > index ? Described(message[index..stop]) : message[index..next]);
            index = next;
        }

        return text.ToString();
    }

    /// <summary>The end of the absolute path that starts here, or the index itself when none starts here.</summary>
    private static int UnknownEnd(string message, int index, int end)
    {
        int root = RootLength(message, index, end);
        if (root == 0)
        {
            return index;
        }

        char before = index > 0 ? message[index - 1] : ' ';
        return before is '\'' or '"' ? QuotedEnd(message, index + root, end, before) : PlainEnd(message, index + root, end);
    }

    /// <summary>The length of the root an absolute path starts with here: a drive root, <c>\\</c>, or one separator before a name; 0 for none.</summary>
    private static int RootLength(string text, int index, int end)
    {
        if (index > 0 && (char.IsLetterOrDigit(text[index - 1]) || text[index - 1] is '_' or '.' || IsSeparator(text[index - 1])))
        {
            return 0;
        }

        if (index + 2 < end && char.IsAsciiLetter(text[index]) && text[index + 1] == ':' && IsSeparator(text[index + 2]))
        {
            return 3;
        }

        if (index + 1 >= end || !IsSeparator(text[index]) || char.IsWhiteSpace(text[index + 1]))
        {
            return 0;
        }

        return text[index] == '\\' && text[index + 1] == '\\' ? 2 : RootOfOne(text[index + 1]);
    }

    private static int RootOfOne(char next)
    {
        return IsSeparator(next) ? 0 : 1;
    }

    private static int QuotedEnd(string message, int from, int end, char quote)
    {
        int stop = message.IndexOfAny([quote, ';', '\r', '\n'], from, end - from);
        return stop < 0 ? end : stop;
    }

    private static int PlainEnd(string message, int from, int end)
    {
        int segment = from;
        for (int index = from; index < end; index++)
        {
            if (EndsPlain(message, index, end, segment))
            {
                return index;
            }

            segment = IsSeparator(message[index]) ? index + 1 : segment;
        }

        return end;
    }

    private static bool EndsPlain(string message, int index, int end, int segment)
    {
        if (Delimiters.Contains(message[index], StringComparison.Ordinal) || IsSentenceEnd(message, index, end))
        {
            return true;
        }

        return char.IsWhiteSpace(message[index]) && (HasExtension(message, segment, index) || !SeparatorAhead(message, index + 1, end));
    }

    /// <summary>Whether the segment so far is a file name with an extension, such as <c>totals.json</c>.</summary>
    private static bool HasExtension(string message, int segment, int index)
    {
        int dot = message.LastIndexOf('.', index - 1, index - segment);
        return dot > segment && dot < index - 1 && message[(dot + 1)..index].All(char.IsLetterOrDigit);
    }

    /// <summary>Whether a separator comes before the next delimiter: white space inside a folder name such as <c>Program Files</c>.</summary>
    private static bool SeparatorAhead(string message, int from, int end)
    {
        for (int index = from; index < end && !Delimiters.Contains(message[index], StringComparison.Ordinal) && !IsSentenceEnd(message, index, end); index++)
        {
            if (IsSeparator(message[index]))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsSentenceEnd(string message, int index, int end)
    {
        return message[index] is '.' or ':' && (index + 1 == end || char.IsWhiteSpace(message[index + 1]));
    }

    /// <summary>A path cut to its last segment; one with fewer than two segments after its root is left as it is.</summary>
    private static string Described(string path)
    {
        string[] segments = (path.Length > 1 && path[1] == ':' ? path[2..] : path).Split(Separators, StringSplitOptions.RemoveEmptyEntries);
        return segments.Length < 2 ? path : segments[^1];
    }

    private static bool IsSeparator(char character)
    {
        return character is '/' or '\\';
    }

    /// <summary>A path the server knows.</summary>
    /// <param name="Path">The path, resolved when it is fully qualified, with no trailing separator.</param>
    /// <param name="Spelling">What a client path is replaced by: the client's own spelling.</param>
    /// <param name="Server">Whether it is the server's repository, described rather than spelled.</param>
    private sealed record Known(string Path, string Spelling, bool Server);
}
