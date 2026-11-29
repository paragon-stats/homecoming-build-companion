using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

using CohEngine.Core.Chain;

namespace CohEngine.Core.Diagnostics;

/// <summary>
/// The one mapping from a failure to read an input to its coded message, used by every command and every MCP tool. A
/// message that already starts with its code is kept, whatever the exception type. A file that is missing or cannot be
/// opened is <c>E72</c> "cannot read"; a file that is not UTF-8, not JSON or of the wrong shape is <c>E72</c> "wrong shape".
/// </summary>
public static partial class InputErrors
{
    [GeneratedRegex(@"^(E\d+|[HP]-[A-Z]+-\d+): ", RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Coded { get; }

    /// <summary>Whether the failure is one an input causes, which a command reports as one line and a tool as a tool error.</summary>
    /// <param name="exception">The failure.</param>
    /// <returns>
    /// True for the input failures <see cref="Message"/> describes. A <see cref="NotSupportedException"/> counts only when
    /// its message carries a code, as the engine's unported features do; any other is a programming error and propagates.
    /// </returns>
    public static bool Handles(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return exception is NotSupportedException
            ? IsCoded(exception.Message)
            : exception is EngineException or ArgumentException or InvalidDataException or IOException or UnauthorizedAccessException or KeyNotFoundException or JsonException or MissingKeyException;
    }

    /// <summary>Whether a message starts with its own code, <c>E&lt;NN&gt;</c> or a rule identifier, and a colon.</summary>
    /// <param name="message">The message.</param>
    /// <returns>True when the message is already coded.</returns>
    public static bool IsCoded(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        return Coded.IsMatch(message);
    }

    /// <summary>The coded message for an input failure.</summary>
    /// <param name="exception">A failure <see cref="Handles"/> accepts.</param>
    /// <param name="given">
    /// Null on the command line, where a file is named by its path and the system's reason is kept. For a tool, the
    /// client's own arguments: a file is then named by its file name only and no system text is added, so the message
    /// carries no path the client did not supply.
    /// </param>
    /// <returns>The message, starting with its code.</returns>
    public static string Message(Exception exception, string? given = null)
    {
        ArgumentNullException.ThrowIfNull(exception);
        string text = exception is ArgumentException { ParamName: { } name }
            ? exception.Message.Replace($" (Parameter '{name}')", string.Empty, StringComparison.Ordinal)
            : exception.Message;
        return exception switch
        {
            _ when IsCoded(text) => text,
            EngineException => text,
            IOException or UnauthorizedAccessException => Unreadable(exception, given),
            DecoderFallbackException => WrongShape("not valid UTF-8", given),
            MissingKeyException => WrongShape("no key " + text, given),
            _ => WrongShape(text, given),
        };
    }

    private static string Unreadable(Exception exception, string? given)
    {
        string? file = (exception as FileNotFoundException)?.FileName;
        string where = (file, given) switch
        {
            (null, null) => "an input file",
            (_, null) => file,
            (null, _) => $"an input file (from {given})",
            _ => $"'{Path.GetFileName(file)}' (from {given})",
        };

        // On the command line the system's own text names the path, as for a missing folder; a tool never passes it on.
        string reason = (exception, given) switch
        {
            (FileNotFoundException, _) => "No such file or directory",
            (_, null) => exception.Message.TrimEnd('.'),
            (DirectoryNotFoundException, _) => "No such file or directory",
            _ => "the file could not be opened",
        };
        return $"{ErrorCodes.E72}: cannot read {where}: {reason}; check that the path exists and is readable";
    }

    private static string WrongShape(string detail, string? given)
    {
        string where = given is null ? $" ({detail})" : $" (from {given})";
        return $"{ErrorCodes.E72}: an input is missing a key or holds the wrong shape{where}; re-dump the build or check the data matches its schema";
    }
}
