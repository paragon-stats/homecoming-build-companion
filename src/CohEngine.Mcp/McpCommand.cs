using System.Text;

using CohEngine.Core.Diagnostics;

namespace CohEngine.Mcp;

/// <summary>The <c>coh-engine mcp</c> command: serves the engine over MCP until the client disconnects.</summary>
public static class McpCommand
{
    private const string Usage = "usage: coh-engine mcp";

    /// <summary>Runs the command.</summary>
    /// <param name="args">The arguments after <c>mcp</c>; none are accepted.</param>
    /// <param name="input">The stream to read requests from; null reads standard input.</param>
    /// <param name="output">The stream to write responses, or the usage line for <c>--help</c>, to; null writes standard output.</param>
    /// <param name="error">Where a usage error goes.</param>
    /// <param name="cancellationToken">Stops the server.</param>
    /// <returns>0 when the client disconnected or after <c>--help</c>, 2 on a bad command line.</returns>
    public static async Task<int> RunAsync(IReadOnlyList<string> args, Stream? input, Stream? output, TextWriter error, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(args);
        CommandOutput.UseLf(error);
        if (UsageError.IsHelp(args))
        {
            await WriteUsageAsync(output, cancellationToken).ConfigureAwait(false);
            return 0;
        }

        if (args.Count != 0)
        {
            await error.WriteAsync(UsageError.Text(Usage, "coh-engine mcp", $"unrecognized arguments: {string.Join(' ', args)}; run coh-engine mcp with no arguments, from an MCP client")).ConfigureAwait(false);
            return UsageError.ExitCode;
        }

        await EngineMcpServer.RunAsync(input, output, cancellationToken).ConfigureAwait(false);
        return 0;
    }

    /// <summary>Writes the usage line to the given stream, or to standard output when there is none.</summary>
    private static async Task WriteUsageAsync(Stream? output, CancellationToken cancellationToken)
    {
        if (output is null)
        {
            await Console.Out.WriteAsync(Usage + "\n").ConfigureAwait(false);
            return;
        }

        await output.WriteAsync(Encoding.UTF8.GetBytes(Usage + "\n"), cancellationToken).ConfigureAwait(false);
    }
}
