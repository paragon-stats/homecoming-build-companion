namespace CohEngine.Core.Diagnostics;

/// <summary>
/// The one form of a bad command line, for every command: the command's usage line, then <c>E230</c>, what is wrong and
/// how to put it right, and exit code 2. The problems below each carry that fix; <c>--help</c> or <c>-h</c> alone after a
/// command prints its usage line and exits 0.
/// </summary>
public static class UsageError
{
    /// <summary>The exit code of a bad command line.</summary>
    public const int ExitCode = 2;

    /// <summary>The text a command writes to standard error for a bad command line.</summary>
    /// <param name="usage">The command's usage line.</param>
    /// <param name="command">The command as typed, for example <c>coh-engine chain</c>.</param>
    /// <param name="problem">What is wrong with the command line and how to correct it, from one of the methods below.</param>
    /// <returns>Two lines, each ending in <c>\n</c>.</returns>
    public static string Text(string usage, string command, string problem)
    {
        return $"{usage}\n{command}: error: {ErrorCodes.E230}: {problem}\n";
    }

    /// <summary>Whether the arguments after a command ask for its usage: <c>--help</c> or <c>-h</c> and nothing else.</summary>
    /// <param name="args">The arguments after the command name.</param>
    /// <returns>True when the command should print its usage line and exit 0.</returns>
    public static bool IsHelp(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        return args is ["--help"] or ["-h"];
    }

    /// <summary>An argument the command does not take.</summary>
    /// <param name="argument">The argument as given.</param>
    /// <param name="options">The options the command takes.</param>
    /// <returns>The problem and its fix.</returns>
    public static string Unrecognized(string argument, IEnumerable<string> options)
    {
        return $"unrecognized arguments: {argument}; remove it, or use one of {string.Join(", ", options)}";
    }

    /// <summary>An option given without its value.</summary>
    /// <param name="option">The option.</param>
    /// <returns>The problem and its fix.</returns>
    public static string MissingValue(string option)
    {
        return $"argument {option}: expected one argument; give a value after {option}";
    }

    /// <summary>A value outside an option's choices.</summary>
    /// <param name="option">The option.</param>
    /// <param name="value">The value given.</param>
    /// <param name="choices">The values the option takes.</param>
    /// <returns>The problem and its fix.</returns>
    public static string InvalidChoice(string option, string value, IEnumerable<string> choices)
    {
        return $"argument {option}: invalid choice: '{value}'; choose one of {string.Join(", ", choices)}";
    }

    /// <summary>A required argument left out.</summary>
    /// <param name="argument">The argument, as the usage line names it.</param>
    /// <param name="fix">What to give, in words: what the argument is and where it goes.</param>
    /// <returns>The problem and its fix.</returns>
    public static string Required(string argument, string fix)
    {
        return $"the following arguments are required: {argument}; {fix}";
    }

    /// <summary>A value an option takes as a number that is not one.</summary>
    /// <param name="option">The option.</param>
    /// <param name="value">The value given.</param>
    /// <param name="unit">What the number counts, for example <c>feet</c>.</param>
    /// <returns>The problem and its fix.</returns>
    public static string NotANumber(string option, string value, string unit)
    {
        return $"argument {option}: invalid float value: '{value}'; give the {unit} as a number, such as 2.5";
    }
}
