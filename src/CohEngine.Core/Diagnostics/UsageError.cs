namespace CohEngine.Core.Diagnostics;

/// <summary>The one form of a bad command line, for every command: the usage line, then the coded problem and its fix, and exit code 2.</summary>
public static class UsageError
{
    /// <summary>The exit code of a bad command line.</summary>
    public const int ExitCode = 2;

    /// <summary>The text a command writes to standard error for a bad command line.</summary>
    /// <param name="usage">The command's usage line.</param>
    /// <param name="command">The command as typed, for example <c>coh-engine chain</c>.</param>
    /// <param name="problem">What is wrong with the command line.</param>
    /// <returns>Two lines, each ending in <c>\n</c>.</returns>
    public static string Text(string usage, string command, string problem)
    {
        return $"{usage}\n{command}: error: {ErrorCodes.E230}: {problem}; correct the command line against the usage line above\n";
    }
}
