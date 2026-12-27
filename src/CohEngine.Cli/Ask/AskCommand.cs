using System.Text.Json;

using CohEngine.Ai;
using CohEngine.Ai.Anthropic;
using CohEngine.Core.BuildFile;
using CohEngine.Core.Diagnostics;
using CohEngine.Core.Registry;
using CohEngine.Mcp;

using Microsoft.Extensions.AI;

namespace CohEngine.Cli.Ask;

/// <summary>The <c>coh-engine ask</c> command: a chat model answers a question about a build by calling the engine's tools.</summary>
public static class AskCommand
{
    /// <summary>The most model replies one question may take; a tool call and its answer count as one round.</summary>
    public const int MaxRounds = 8;

    /// <summary>The output limit per reply; the Anthropic client's default of 1024 cuts a long answer short.</summary>
    public const int MaxOutputTokens = 4096;

    private const string Usage = "usage: coh-engine ask --build <dump-dir|file.mbd> --model NAME [--mids-dir DIR] [--provider anthropic|openai|mistral|local] [--base-url URL] [--api-key-env NAME] [--] <question>";

    /// <summary>Runs the command.</summary>
    /// <param name="args">The arguments after <c>ask</c>.</param>
    /// <param name="output">Where the answer goes.</param>
    /// <param name="error">Where a usage or run error goes.</param>
    /// <param name="mbdSource">Resolves a <c>.mbd</c> build; null reports the <c>.mbd</c> form as unavailable.</param>
    /// <param name="handler">Replaces the network layer; tests pass a fake, the program passes null.</param>
    /// <param name="baseUrlEnvironmentVariable">Replaces <c>ANTHROPIC_BASE_URL</c>; tests name an unset variable, the program passes null.</param>
    /// <param name="cancellationToken">Stops the command.</param>
    /// <returns>0 with the answer on <paramref name="output"/>, 1 on a failed run, 2 on a bad command line.</returns>
    public static async Task<int> RunAsync(IReadOnlyList<string> args, TextWriter output, TextWriter error, IMbdBuildSource? mbdSource, HttpMessageHandler? handler, string? baseUrlEnvironmentVariable, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);
        CommandOutput.UseLf(output, error);
        if (UsageError.IsHelp(args))
        {
            await output.WriteLineAsync(Usage).ConfigureAwait(false);
            return 0;
        }

        if (!AskArguments.TryParse(args, out AskArguments? parsed, out string problem))
        {
            await error.WriteAsync(UsageError.Text(Usage, "coh-engine ask", problem)).ConfigureAwait(false);
            return UsageError.ExitCode;
        }

        string message;
        try
        {
            IReadOnlyList<AIFunction> tools = LoadTools(parsed.BuildPath, parsed.MidsDirectory, mbdSource);
            using IChatClient client = ChatClientFactory.Create(new ChatProviderOptions(parsed.Provider, parsed.Preset, parsed.Model, parsed.BaseUrl, parsed.ApiKeyEnvironmentVariable, handler, baseUrlEnvironmentVariable));
            AskReply reply = await AskLoop.RunAsync(client, tools, parsed.Question, MaxRounds, cancellationToken).ConfigureAwait(false);
            await output.WriteLineAsync(reply.Text).ConfigureAwait(false);
            if (!reply.Truncated)
            {
                return 0;
            }

            message = $"{AskErrorCodes.ReplyCutOff}: the reply stopped at the output limit of {AskCommand.MaxOutputTokens} tokens, so the answer above is incomplete; ask a narrower question";
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return 1;
        }
        catch (OperationCanceledException)
        {
            message = $"{AskErrorCodes.ProviderReply}: the provider did not answer in time; check the base URL or try again";
        }
        catch (Exception exception) when (exception is EngineException or InvalidOperationException or ChatProviderException)
        {
            // Each of these carries its own E-code message, written without the key or the response body.
            message = exception.Message;
        }
        catch (AnthropicApiException exception)
        {
            // The API's own status, type and message, which never hold the key.
            message = $"{AiErrorCodes.ProviderRejected}: {exception.Message}; check the key in the variable --api-key-env names, the model name and the provider's status";
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            message = $"{AskErrorCodes.ProviderReply}: the provider did not give a usable reply ({exception.GetType().Name}); check the base URL and the model name";
        }

        await error.WriteLineAsync("error: " + message).ConfigureAwait(false);
        return 1;
    }

    /// <summary>The tools on offer for the build; the build and its shared dump directory are checked as <c>validate</c> checks them, before any model call.</summary>
    private static List<AIFunction> LoadTools(string buildPath, string? midsDirectory, IMbdBuildSource? mbdSource)
    {
        BuildPaths.RequireBuild(buildPath, "--build");
        EngineToolSpec rules = EngineToolCatalog.DumpTools.First(tool => string.Equals(tool.Name, "rules", StringComparison.Ordinal));
        if (BuildPaths.IsMbd(buildPath))
        {
            // A .mbd holds no dump, so only the rules and the validation of the file itself are on offer.
            IMbdBuildSource source = mbdSource ?? throw new EngineException($"{ErrorCodes.E72}: cannot read {buildPath}: .mbd validation is not available in this build; ask about a Mids dump directory instead");
            SharedFileSet sharedFiles = BuildPaths.MbdSharedFileSet(midsDirectory, "--mids-dir");
            string validation = Load(buildPath, () => DiagnosticFormatter.FormatJson(ValidateCommand.RunMbd(source, buildPath, sharedFiles)));
            return [Wrap(rules, buildPath, midsDirectory), new EngineAiFunction("validate", ToolDescriptions.ValidateFile, """{"type":"object","properties":{}}""", _ => validation)];
        }

        // The loader validate uses: a directory that is not a dump fails here, before any model call.
        string mids = BuildPaths.ValidationMidsDirectory(midsDirectory, buildPath, "--mids-dir");
        Load(buildPath, () => ValidateCommand.RunDump(buildPath, mids));
        return [.. EngineToolCatalog.DumpTools.Select(tool => Wrap(tool, buildPath, mids))];
    }

    /// <summary>Reads the build; a failure that carries its own code keeps it, any other is E170 with the reader's reason.</summary>
    private static T Load<T>(string path, Func<T> read)
    {
        try
        {
            return read();
        }
        catch (Exception exception) when (InputErrors.Handles(exception))
        {
            string message = InputErrors.IsCoded(exception.Message)
                ? InputErrors.Message(exception)
                : $"{AskErrorCodes.BuildUnreadable}: cannot read the build '{path}' ({exception.Message}); give a Mids dump directory or a readable .mbd";
            throw new EngineException(message, exception);
        }
    }

    private static EngineAiFunction Wrap(EngineToolSpec spec, string buildPath, string? midsDirectory)
    {
        return new EngineAiFunction(spec.Name, spec.Description, spec.SchemaJson, arguments => EngineToolCatalog.Call(spec, buildPath, arguments, midsDirectory));
    }
}
