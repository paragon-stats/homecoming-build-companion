using System.Globalization;

using CohEngine.Core.Diagnostics;
using CohEngine.Mcp;

using Microsoft.Extensions.AI;

namespace CohEngine.Cli.Ask;

/// <summary>Asks the model, runs the tools it calls and sends the results back until it answers in text.</summary>
internal static class AskLoop
{
    private const string SystemPrompt = "You answer questions about one Homecoming build. Call the tools for every number and rule; do not guess. Answer briefly in plain text.";

    public static async Task<AskReply> RunAsync(IChatClient client, IReadOnlyList<AIFunction> tools, string question, int maxRounds, CancellationToken cancellationToken)
    {
        List<ChatMessage> messages = [new(ChatRole.System, SystemPrompt), new(ChatRole.User, question)];
        ChatOptions options = new() { Tools = [.. tools], MaxOutputTokens = AskCommand.MaxOutputTokens };
        for (int round = 0; round < maxRounds; round++)
        {
            ChatResponse response = await client.GetResponseAsync(messages, options, cancellationToken).ConfigureAwait(false);
            messages.AddRange(response.Messages);
            List<FunctionCallContent> calls = [.. response.Messages.SelectMany(message => message.Contents).OfType<FunctionCallContent>()];
            if (calls.Count == 0)
            {
                return string.IsNullOrWhiteSpace(response.Text)
                    ? throw new EngineException($"{AskErrorCodes.ProviderReply}: the model returned no text; try again or use another model")
                    : new AskReply(response.Text, response.FinishReason == ChatFinishReason.Length);
            }

            List<AIContent> results = [];
            foreach (FunctionCallContent call in calls)
            {
                results.Add(new FunctionResultContent(call.CallId, await RunToolAsync(tools, call, cancellationToken).ConfigureAwait(false)));
            }

            messages.Add(new ChatMessage(ChatRole.Tool, results));
        }

        throw new EngineException(string.Create(CultureInfo.InvariantCulture, $"{AskErrorCodes.RoundLimit}: the model was still calling tools after {maxRounds} rounds; ask a narrower question or use a stronger model"));
    }

    private static async Task<object?> RunToolAsync(IReadOnlyList<AIFunction> tools, FunctionCallContent call, CancellationToken cancellationToken)
    {
        // Arguments the client could not read are E231 alone, and a tool not on offer is E231 naming it: never the reader's message.
        if (call.Exception is not null)
        {
            return "error: " + ToolErrorText.Compose(ErrorCodes.E231, argument: null, expected: null);
        }

        AIFunction? tool = tools.FirstOrDefault(candidate => string.Equals(candidate.Name, call.Name, StringComparison.Ordinal));
        return tool is null
            ? "error: " + ToolErrorText.Compose(ErrorCodes.E231, new ToolArgument("name", call.Name), ErrorCodeTable.ToolOnOffer)
            : await tool.InvokeAsync(new AIFunctionArguments(call.Arguments, StringComparer.Ordinal), cancellationToken).ConfigureAwait(false);
    }
}
