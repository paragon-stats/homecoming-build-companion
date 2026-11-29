using System.Text.Json;

using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace CohEngine.Mcp;

/// <summary>
/// The server's one call-tool filter: it checks the arguments against the tool's input schema, runs the tool, and turns
/// every failure, argument binding included, into a tool error (<c>isError: true</c>) whose text <see cref="ToolErrors"/>
/// builds. A protocol error and a cancellation the client asked for keep the SDK's own handling.
/// </summary>
internal static class ToolErrorFilter
{
    /// <summary>Wraps the call-tool handler.</summary>
    /// <param name="next">The rest of the pipeline: the SDK's binding and the tool.</param>
    /// <returns>The wrapped handler.</returns>
    public static McpRequestHandler<CallToolRequestParams, CallToolResult> Wrap(McpRequestHandler<CallToolRequestParams, CallToolResult> next)
    {
        return async (context, cancellationToken) =>
        {
            IDictionary<string, JsonElement>? arguments = context.Params?.Arguments;
            try
            {
                if (context.MatchedPrimitive is McpServerTool tool)
                {
                    ToolArgumentCheck.Require(tool.ProtocolTool.InputSchema, arguments);
                }

                return await next(context, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception) when (IsToolFailure(exception, cancellationToken))
            {
                return Refusal(exception, arguments);
            }
        };
    }

    /// <summary>Whether a failure becomes a tool error: anything but a protocol error or a cancellation the client asked for, as the SDK decides.</summary>
    /// <param name="exception">The failure.</param>
    /// <param name="cancellationToken">The call's token.</param>
    /// <returns>True when the filter answers it with a tool error.</returns>
    internal static bool IsToolFailure(Exception exception, CancellationToken cancellationToken)
    {
        return exception is not McpProtocolException && !(exception is OperationCanceledException && cancellationToken.IsCancellationRequested);
    }

    /// <summary>The tool error for a failure.</summary>
    /// <param name="exception">The failure.</param>
    /// <param name="arguments">The arguments as the client sent them.</param>
    /// <returns>A tool result with <c>isError: true</c> and the controlled text.</returns>
    internal static CallToolResult Refusal(Exception exception, IDictionary<string, JsonElement>? arguments)
    {
        string text = ToolErrors.Describe(exception, name => new ToolArgument(name, ValueOf(arguments, name)));
        return new CallToolResult { IsError = true, Content = [new TextContentBlock { Text = text }] };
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
