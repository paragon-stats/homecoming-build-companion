using System.Text.Encodings.Web;
using System.Text.Json;

using CohEngine.Core.Diagnostics;

using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace CohEngine.Mcp;

/// <summary>
/// The server's one call-tool filter: it checks the arguments against the tool's published input schema, runs the tool,
/// and answers every other failure, argument binding included, with a tool error (<c>isError: true</c>) whose text
/// <see cref="ToolErrorText"/> builds, then writes one log line for it. Three exceptions pass through to the SDK,
/// which handles them as it does without the filter: an <see cref="McpProtocolException"/> (an unknown tool among them),
/// an <see cref="InputRequiredException"/> (the SDK's multi-round-trip control flow, which it rethrows itself), and an
/// <see cref="OperationCanceledException"/> while the call's token is cancelled.
/// </summary>
internal static class ToolErrorFilter
{
    /// <summary>Wraps the call-tool handler.</summary>
    /// <param name="next">The rest of the pipeline: the SDK's binding and the tool.</param>
    /// <param name="log">Where the log lines go: standard error, or a writer a test reads.</param>
    /// <param name="detail">Whether each line carries the failure's full exception too, which the operator switches on with <c>--log-detail</c>.</param>
    /// <returns>The wrapped handler.</returns>
    public static McpRequestHandler<CallToolRequestParams, CallToolResult> Wrap(McpRequestHandler<CallToolRequestParams, CallToolResult> next, TextWriter log, bool detail)
    {
        return async (context, cancellationToken) =>
        {
            IDictionary<string, JsonElement>? arguments = context.Params?.Arguments;
            McpServerTool? tool = context.MatchedPrimitive as McpServerTool;
            try
            {
                if (tool is not null)
                {
                    ToolArgumentCheck.Require(tool.ProtocolTool.InputSchema, arguments);
                }

                return await next(context, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception) when (IsToolFailure(exception, cancellationToken))
            {
                return Refusal(exception, arguments, log, tool?.ProtocolTool.Name ?? "unknown", detail);
            }
        };
    }

    /// <summary>Whether a failure becomes a tool error: anything but the three the SDK handles itself (see the class summary).</summary>
    /// <param name="exception">The failure.</param>
    /// <param name="cancellationToken">The call's token.</param>
    /// <returns>True when the filter answers it with a tool error.</returns>
    internal static bool IsToolFailure(Exception exception, CancellationToken cancellationToken)
    {
        return exception is not (McpProtocolException or InputRequiredException) && !(exception is OperationCanceledException && cancellationToken.IsCancellationRequested);
    }

    /// <summary>
    /// The tool error for a failure, then its log line. It never throws: if the text cannot be composed, the client is sent
    /// <see cref="ToolErrorText.LastResort"/>; the log line is written after the text is settled, and a failure to write it
    /// changes nothing the client is sent.
    /// </summary>
    /// <param name="exception">The failure.</param>
    /// <param name="arguments">The arguments as the client sent them.</param>
    /// <param name="log">Where the log line goes.</param>
    /// <param name="tool">The tool's name, as the server publishes it.</param>
    /// <param name="detail">Whether the line carries the full exception as well.</param>
    /// <returns>A tool result with <c>isError: true</c> and the controlled text.</returns>
    internal static CallToolResult Refusal(Exception exception, IDictionary<string, JsonElement>? arguments, TextWriter log, string tool, bool detail)
    {
        string text;
        try
        {
            text = ToolErrorText.Describe(exception, name => ValueOf(arguments, name));
        }
        catch (Exception composing) when (composing is not OutOfMemoryException)
        {
            // A failure here would reach the SDK, which answers -32603; the client gets E232's fixed text instead.
            text = ToolErrorText.LastResort;
        }

        try
        {
            log.WriteLine(LogLine(exception, tool, detail));
        }
        catch (Exception writing) when (writing is not OutOfMemoryException)
        {
            // The answer is already settled; a log the server cannot write loses only this line.
        }

        return new CallToolResult { IsError = true, Content = [new TextContentBlock { Text = text }] };
    }

    /// <summary>
    /// The one log line of a failure: the tool, the failure's own code (or <c>E232</c> for one without a code) and the
    /// exception type, and with <paramref name="detail"/> the full exception, escaped by <see cref="JavaScriptEncoder.Default"/>
    /// so the line is printable ASCII and a line break the client sent cannot start a line of its own.
    /// </summary>
    /// <param name="exception">The failure.</param>
    /// <param name="tool">The tool's name.</param>
    /// <param name="detail">Whether the full exception is added.</param>
    /// <returns>The line, without its line ending.</returns>
    internal static string LogLine(Exception exception, string tool, bool detail)
    {
        string summary = $"coh-engine mcp: tool {tool} failed with {InputErrors.Code(exception) ?? ErrorCodes.E232} ({exception.GetType().Name})";
        return detail ? summary + ": " + JavaScriptEncoder.Default.Encode(exception.ToString()) : summary;
    }

    /// <summary>The value the client sent for an argument, or for a member of one such as <c>options.stance</c>.</summary>
    private static string? ValueOf(IDictionary<string, JsonElement>? arguments, string name)
    {
        if (arguments is null)
        {
            return null;
        }

        if (arguments.TryGetValue(name, out JsonElement value))
        {
            return Text(value);
        }

        int dot = name.IndexOf('.', StringComparison.Ordinal);
        return dot > 0 && arguments.TryGetValue(name[..dot], out JsonElement parent) && parent.ValueKind == JsonValueKind.Object && parent.TryGetProperty(name[(dot + 1)..], out JsonElement member)
            ? Text(member)
            : null;
    }

    private static string Text(JsonElement value)
    {
        return value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : value.GetRawText();
    }
}
