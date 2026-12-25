namespace CohEngine.Core.Diagnostics;

/// <summary>The one line ending of every command's output: <c>\n</c> on every platform, whatever the writers would use.</summary>
public static class CommandOutput
{
    /// <summary>Makes both writers end their lines with <c>\n</c>; every command calls it before it writes.</summary>
    /// <param name="output">Where the command's normal output goes.</param>
    /// <param name="error">Where its errors go.</param>
    public static void UseLf(TextWriter output, TextWriter error)
    {
        UseLf(output);
        UseLf(error);
    }

    /// <summary>Makes the writer end its lines with <c>\n</c>, for a command that writes only errors as text.</summary>
    /// <param name="writer">The writer.</param>
    public static void UseLf(TextWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.NewLine = "\n";
    }
}
