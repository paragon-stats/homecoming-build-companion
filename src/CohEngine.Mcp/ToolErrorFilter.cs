using System.Text.Encodings.Web;
using System.Text.Json;

using CohEngine.Core.Diagnostics;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace CohEngine.Mcp;

/// <summary>
/// The server's one call-tool filter: it checks the arguments against the tool's published input schema, runs the tool,
/// and answers every other failure, argument binding included, with a tool error (<c>isError: true</c>) whose text
/// <see cref="ToolErrorText"/> builds, and one log line on standard error. Three exceptions pass through to the SDK,
/// which handles them as it does without the filter: an <see cref="McpProtocolException"/> (an unknown tool among them),
/// an <see cref="InputRequiredException"/> (the SDK's multi-round-trip control flow, which it rethrows itself), and an
/// <see cref="OperationCanceledException"/> while the call's token is cancelled.
/// </summary>
internal static partial class ToolErrorFilter
{
    /// <summary>Wraps the call-tool handler.</summary>
    /// <param name="next">The rest of the pipeline: the SDK's binding and the tool.</param>
    /// <param name="detail">Whether each failure's full exception is logged too, which the operator switches on with <c>--log-detail</c>.</param>
    /// <returns>The wrapped handler.</returns>
    public static McpRequestHandler<CallToolRequestParams, CallToolResult> Wrap(McpRequestHandler<CallToolRequestParams, CallToolResult> next, bool detail)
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
                ILogger logger = context.Services?.GetService<ILoggerFactory>()?.CreateLogger(typeof(ToolErrorFilter)) ?? NullLogger.Instance;
                return Refusal(exception, arguments, logger, tool?.ProtocolTool.Name ?? "unknown", detail);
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

    /// <summary>The tool error for a failure, and its log lines. It never throws: if the text or the log cannot be written, the client is sent <see cref="ToolErrorText.LastResort"/>.</summary>
    /// <param name="exception">The failure.</param>
    /// <param name="arguments">The arguments as the client sent them.</param>
    /// <param name="logger">Where the log lines go.</param>
    /// <param name="tool">The tool's name, as the server publishes it.</param>
    /// <param name="detail">Whether the full exception is logged as well.</param>
    /// <returns>A tool result with <c>isError: true</c> and the controlled text.</returns>
    internal static CallToolResult Refusal(Exception exception, IDictionary<string, JsonElement>? arguments, ILogger logger, string tool, bool detail)
    {
        string text;
        try
        {
            text = ToolErrorText.Describe(exception, name => ValueOf(arguments, name));
            Failed(logger, tool, ToolErrorText.CodeOf(exception), exception.GetType().Name);
            if (detail)
            {
                FailedInDetail(logger, tool, OneLine(exception.ToString()));
            }
        }
        catch (Exception composing) when (composing is not OutOfMemoryException)
        {
            // A failure here would reach the SDK, which answers -32603; the client gets E232's fixed text instead.
            text = ToolErrorText.LastResort;
        }

        return new CallToolResult { IsError = true, Content = [new TextContentBlock { Text = text }] };
    }

    /// <summary>A log text on one line: every code unit outside a valid surrogate pair made U+FFFD, and every line break, control character, quote and backslash escaped as in JSON.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The escaped text.</returns>
    internal static string OneLine(string text)
    {
        return JsonEncodedText.Encode(string.Concat(text.EnumerateRunes()), JavaScriptEncoder.UnsafeRelaxedJsonEscaping).Value;
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Error, Message = "tool {Tool} failed with {Code} ({ExceptionType})")]
    private static partial void Failed(ILogger logger, string tool, string code, string exceptionType);

    [LoggerMessage(EventId = 2, Level = LogLevel.Error, Message = "tool {Tool} failure in detail: {Detail}")]
    private static partial void FailedInDetail(ILogger logger, string tool, string detail);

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
