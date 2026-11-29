using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

using CohEngine.Core.Diagnostics;

namespace CohEngine.Mcp;

/// <summary>
/// Builds the text of every tool error a client or a model is sent, from parts the server controls: the code, its fixed
/// summary and fix from <see cref="ErrorCodeTable"/>, the client's own argument, and a fixed expected file or value. It
/// takes no message, so no engine text, system text or path of the server's can reach the client through it.
/// </summary>
internal static class ToolErrorText
{
    /// <summary>The most characters of a client's value or argument name an error echoes; the rest is cut before it is read.</summary>
    public const int MaxEcho = 200;

    private const string OptionsPrefix = "options.";

    /// <summary>Gets the text sent when a tool error cannot be composed: <c>E232</c>'s fixed summary and fix, with nothing of the call.</summary>
    public static string LastResort { get; } = $"{ErrorCodes.E232}: {ErrorCodeTable.Rows[ErrorCodes.E232].Summary}; {ErrorCodeTable.Rows[ErrorCodes.E232].Fix}";

    /// <summary>The code a failure is sent as: its own code when <see cref="ErrorCodeTable"/> has a row for it, otherwise <c>E232</c>.</summary>
    /// <param name="exception">The failure.</param>
    /// <returns>The code.</returns>
    public static string CodeOf(Exception exception)
    {
        return InputErrors.Code(exception) is { } code && ErrorCodeTable.Rows.ContainsKey(code) ? code : ErrorCodes.E232;
    }

    /// <summary>The tool error for a failure. Only its code, the argument it names and the file or value it expected are taken from it; its message is not.</summary>
    /// <param name="exception">The failure.</param>
    /// <param name="valueOf">The value the client sent for an argument, by the server's name for it; null when none was sent.</param>
    /// <param name="flat">True for <c>ask</c>, whose model sends the planning options flat: <c>target</c>, not <c>options.target</c>.</param>
    /// <returns>The text: the code's fixed summary and fix, the client's argument, and what was expected.</returns>
    public static string Describe(Exception exception, Func<string, string?> valueOf, bool flat = false)
    {
        string code = CodeOf(exception);
        EngineException? refusal = exception as EngineException;
        string? argument = refusal?.Argument ?? ErrorCodeTable.Rows[code].Argument;
        string? expected = refusal?.Expected ?? Path.GetFileName((exception as FileNotFoundException)?.FileName);
        return Compose(code, argument is null ? null : new ToolArgument(argument, valueOf(argument)), expected, flat);
    }

    /// <summary>Builds a tool error.</summary>
    /// <param name="code">The error code; one <see cref="ErrorCodeTable"/> does not hold is sent as <c>E232</c>.</param>
    /// <param name="argument">The argument the error is about, by the server's name for it, or null.</param>
    /// <param name="expected">The file or value that was expected; given only when <see cref="ErrorCodeTable.IsExpected"/> holds it.</param>
    /// <param name="flat">True for <c>ask</c>: the planning options are named without <c>options.</c>, in the argument and in the fixed text.</param>
    /// <returns>
    /// <c>E&lt;NN&gt;: &lt;summary&gt;; argument "&lt;name&gt;" is "&lt;value&gt;"; expected [file ]&lt;file or value&gt;; &lt;fix&gt;</c>, on one
    /// line, with the parts that do not apply left out. The name and value are JSON string literals, so neither can end its
    /// own quoting or add a clause. The fix is the row's fix for that argument when it has one.
    /// </returns>
    public static string Compose(string code, ToolArgument? argument, string? expected, bool flat = false)
    {
        string key = ErrorCodeTable.Rows.ContainsKey(code) ? code : ErrorCodes.E232;
        ErrorCodeRow row = ErrorCodeTable.Rows[key];
        StringBuilder text = new($"{key}: {Named(row.Summary, flat)}");
        if (argument is not null)
        {
            string name = flat && argument.Name.StartsWith(OptionsPrefix, StringComparison.Ordinal) ? argument.Name[OptionsPrefix.Length..] : argument.Name;
            text.Append("; argument ").Append(Echo(name));
            if (argument.Value is not null)
            {
                text.Append(" is ").Append(Echo(argument.Value));
            }
        }

        if (expected is not null && ErrorCodeTable.IsExpected(expected))
        {
            text.Append("; expected ").Append(ErrorCodeTable.ExpectedFiles.Contains(expected) ? "file " : string.Empty).Append(Named(expected, flat));
        }

        string fix = argument is not null && row.Fixes?.GetValueOrDefault(argument.Name) is { } specific ? specific : row.Fix;
        return text.Append("; ").Append(Named(fix, flat)).ToString();
    }

    /// <summary>
    /// A client's text as a JSON string literal: cut to <see cref="MaxEcho"/> characters first, so a long value is never
    /// copied whole; every code unit outside a valid surrogate pair made U+FFFD; and every character outside printable
    /// ASCII, the quote and the backslash escaped by the JSON encoder, so the literal is printable ASCII on one line.
    /// </summary>
    private static string Echo(string value)
    {
        int keep = Math.Min(value.Length, MaxEcho);
        if (keep < value.Length && char.IsHighSurrogate(value[keep - 1]))
        {
            // A cut between the halves of a surrogate pair would leave half a character.
            keep--;
        }

        string whole = string.Concat(value[..keep].EnumerateRunes());
        string literal = '"' + JsonEncodedText.Encode(whole, JavaScriptEncoder.Default).Value + '"';
        return keep == value.Length ? literal : string.Create(CultureInfo.InvariantCulture, $"{literal} (cut to {keep} of {value.Length} characters)");
    }

    // The model behind ask sends the chain tool's planning options flat, so its names and fixes leave out "options.".
    private static string Named(string text, bool flat)
    {
        return flat ? text.Replace(OptionsPrefix, string.Empty, StringComparison.Ordinal) : text;
    }
}
