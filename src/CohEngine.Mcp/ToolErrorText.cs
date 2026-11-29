using System.Globalization;
using System.Text;

using CohEngine.Core.Diagnostics;

namespace CohEngine.Mcp;

/// <summary>
/// Builds the text of every tool error a client or a model is sent, from parts the server controls: the code, its fixed
/// summary and fix from <see cref="ErrorCodeTable"/>, the client's own argument, and a fixed expected file name. It
/// takes no message, so no engine text, system text or path of the server's can reach the client through it.
/// </summary>
public static class ToolErrorText
{
    /// <summary>The most characters of a client's value or argument name an error echoes; the rest is cut.</summary>
    public const int MaxEcho = 200;

    /// <summary>The character an echoed control, format or line-break character becomes: U+FFFD.</summary>
    public const char Replacement = (char)0xFFFD;

    /// <summary>Builds a tool error.</summary>
    /// <param name="code">The error code; one <see cref="ErrorCodeTable"/> does not hold is sent as <c>E232</c>.</param>
    /// <param name="argument">The client argument the error is about, or null.</param>
    /// <param name="expected">The file or value that was expected; given only when it is one of <see cref="ErrorCodeTable.ExpectedFiles"/> or <see cref="ErrorCodeTable.ExpectedValues"/>.</param>
    /// <returns><c>E&lt;NN&gt;: &lt;summary&gt;; argument &lt;name&gt; '&lt;value&gt;'; expected [file] &lt;what&gt;; &lt;fix&gt;</c>, with the parts that do not apply left out, on one line.</returns>
    public static string Compose(string code, ToolArgument? argument, string? expected)
    {
        (string key, ErrorCodeRow row) = ErrorCodeTable.Rows.TryGetValue(code, out ErrorCodeRow? found)
            ? (code, found)
            : (ErrorCodes.E232, ErrorCodeTable.Rows[ErrorCodes.E232]);
        StringBuilder text = new($"{key}: {row.Summary}");
        if (argument is not null)
        {
            text.Append("; argument ").Append(Echo(argument.Name, quote: false));
            if (argument.Value is not null)
            {
                text.Append(' ').Append(Echo(argument.Value, quote: true));
            }
        }

        if (expected is not null && ErrorCodeTable.ExpectedFiles.Contains(expected))
        {
            text.Append("; expected file ").Append(expected);
        }
        else if (expected is not null && ErrorCodeTable.ExpectedValues.Contains(expected))
        {
            text.Append("; expected ").Append(expected);
        }

        return text.Append("; ").Append(row.Fix).ToString();
    }

    /// <summary>A client's text made safe to echo: every control, format or line-break character becomes U+FFFD, and past <see cref="MaxEcho"/> characters it is cut, with a note of its length.</summary>
    private static string Echo(string value, bool quote)
    {
        string clean = string.Concat(value.Select(character => IsUnsafe(character) ? Replacement : character));
        string mark = quote ? "'" : string.Empty;
        if (clean.Length <= MaxEcho)
        {
            return mark + clean + mark;
        }

        // A cut between the halves of a surrogate pair would leave half a character.
        int keep = char.IsHighSurrogate(clean[MaxEcho - 1]) ? MaxEcho - 1 : MaxEcho;
        return string.Create(CultureInfo.InvariantCulture, $"{mark}{clean[..keep]}{mark} (cut to {keep} of {clean.Length} characters)");
    }

    private static bool IsUnsafe(char character)
    {
        return char.GetUnicodeCategory(character) is UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator;
    }
}
