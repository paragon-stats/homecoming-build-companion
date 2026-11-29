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

    /// <summary>The code of an input failure: the one its message starts with, or <c>E72</c> for an uncoded read or shape failure.</summary>
    /// <param name="exception">The failure.</param>
    /// <returns>The code, or null for a failure <see cref="Handles"/> does not accept.</returns>
    public static string? Code(Exception exception)
    {
        if (!Handles(exception))
        {
            return null;
        }

        Match coded = Coded.Match(exception.Message);
        return coded.Success ? coded.Value[..^2] : ErrorCodes.E72;
    }

    /// <summary>The coded message for an input failure.</summary>
    /// <param name="exception">A failure <see cref="Handles"/> accepts.</param>
    /// <returns>The message, starting with its code.</returns>
    public static string Message(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        string text = exception is ArgumentException { ParamName: { } name }
            ? exception.Message.Replace($" (Parameter '{name}')", string.Empty, StringComparison.Ordinal)
            : exception.Message;
        return exception switch
        {
            _ when IsCoded(text) => text,
            EngineException => text,
            IOException or UnauthorizedAccessException => Unreadable(exception),
            DecoderFallbackException => WrongShape("not valid UTF-8"),
            MissingKeyException => WrongShape("no key " + text),
            _ => WrongShape(text),
        };
    }

    private static string Unreadable(Exception exception)
    {
        // The system's own text names the path, as for a missing folder; a missing file is named by its path.
        string where = (exception as FileNotFoundException)?.FileName ?? "an input file";
        string reason = exception is FileNotFoundException ? "No such file or directory" : exception.Message.TrimEnd('.');
        return $"{ErrorCodes.E72}: cannot read {where}: {reason}; check that the path exists and is readable";
    }

    private static string WrongShape(string detail)
    {
        return $"{ErrorCodes.E72}: an input is missing a key or holds the wrong shape ({detail}); re-dump the build or check the data matches its schema";
    }
}
