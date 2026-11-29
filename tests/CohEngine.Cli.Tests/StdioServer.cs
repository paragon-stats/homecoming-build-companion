using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;

namespace CohEngine.Cli.Tests;

/// <summary>The real <c>coh-engine mcp</c> process over stdio: requests go to its standard input, every line of its standard output is kept.</summary>
internal static class StdioServer
{
    /// <summary>Starts the server, sends the handshake and one <c>tools/call</c> per entry, and reads until every call is answered.</summary>
    /// <param name="executable">The CLI executable.</param>
    /// <param name="workingDirectory">The server's working directory.</param>
    /// <param name="calls">The tool name and arguments of each call; call <c>i</c> has id <c>i + 1</c>.</param>
    /// <returns>Every line the server wrote to standard output, and all it wrote to standard error.</returns>
    public static async Task<(List<string> Lines, string Error)> RunAsync(string executable, string workingDirectory, IReadOnlyList<(string Tool, JsonObject Arguments)> calls)
    {
        ProcessStartInfo start = new(executable, ["mcp"])
        {
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
        };
        using Process server = Process.Start(start) ?? throw new InvalidOperationException("the server did not start");
        Task<string> error = server.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
        await server.StandardInput.WriteAsync("""{"jsonrpc":"2.0","id":0,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"stdio-test","version":"1"}}}""" + "\n").ConfigureAwait(false);
        await server.StandardInput.WriteAsync("""{"jsonrpc":"2.0","method":"notifications/initialized"}""" + "\n").ConfigureAwait(false);
        for (int index = 0; index < calls.Count; index++)
        {
            JsonObject request = new()
            {
                ["jsonrpc"] = "2.0",
                ["id"] = index + 1,
                ["method"] = "tools/call",
                ["params"] = new JsonObject { ["name"] = calls[index].Tool, ["arguments"] = calls[index].Arguments.DeepClone() },
            };
            await server.StandardInput.WriteAsync(request.ToJsonString() + "\n").ConfigureAwait(false);
        }

        await server.StandardInput.FlushAsync(TestContext.Current.CancellationToken).ConfigureAwait(false);
        List<string> lines = [];
        int answered = 0;
        while (answered <= calls.Count && await server.StandardOutput.ReadLineAsync(TestContext.Current.CancellationToken).ConfigureAwait(false) is { } line)
        {
            lines.Add(line);
            answered += JsonNode.Parse(line)?["id"] is null ? 0 : 1;
        }

        server.StandardInput.Close();
        lines.AddRange((await server.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken).ConfigureAwait(false)).Split('\n', StringSplitOptions.RemoveEmptyEntries));
        await server.WaitForExitAsync(TestContext.Current.CancellationToken).ConfigureAwait(false);
        return (lines, await error.ConfigureAwait(false));
    }
}
