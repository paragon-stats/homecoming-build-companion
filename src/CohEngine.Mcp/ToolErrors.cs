using CohEngine.Core.Diagnostics;

namespace CohEngine.Mcp;

/// <summary>
/// Turns a tool's failure into the text a client is sent, through <see cref="ToolErrorText"/>. Only the failure's code,
/// the argument it names and a file name it expected are taken from it; its message is not.
/// </summary>
public static class ToolErrors
{
    /// <summary>The tool error for a failure.</summary>
    /// <param name="exception">The failure.</param>
    /// <param name="argumentOf">The client's argument of a name, as the client named and sent it.</param>
    /// <returns>The text: the code's fixed summary and fix, the client's argument, and what was expected.</returns>
    public static string Describe(Exception exception, Func<string, ToolArgument> argumentOf)
    {
        ArgumentNullException.ThrowIfNull(exception);
        ArgumentNullException.ThrowIfNull(argumentOf);
        string code = InputErrors.Code(exception) ?? ErrorCodes.E232;
        EngineException? refusal = exception as EngineException;
        string? argument = refusal?.Argument ?? ErrorCodeTable.Rows.GetValueOrDefault(code)?.Argument;
        string? expected = refusal?.Expected ?? Path.GetFileName((exception as FileNotFoundException)?.FileName);
        return ToolErrorText.Compose(code, argument is null ? null : argumentOf(argument), expected);
    }
}
