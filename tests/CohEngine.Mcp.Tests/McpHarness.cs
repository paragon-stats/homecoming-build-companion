using System.IO.Pipelines;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using CohEngine.Core.Diagnostics;
using CohEngine.TestSupport;

using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace CohEngine.Mcp.Tests;

/// <summary>The shared fixture store and an in-process client wired to the server over a pair of pipes.</summary>
internal sealed partial class McpHarness : IAsyncDisposable
{
    private readonly Stream requests;
    private readonly Stream responses;
    private readonly Stream serverReads;
    private readonly Stream serverWrites;
    private readonly Task serverRun;
    private McpClient? client;
    private Dictionary<string, JsonElement>? schemas;

    private McpHarness(TextWriter log)
    {
        // In memory, because a read waiting on an operating-system pipe holds a pool thread, and a busy runner then has none left to answer the handshake.
        Pipe toServer = new();
        Pipe toClient = new();
        requests = toServer.Writer.AsStream();
        responses = toClient.Reader.AsStream();
        serverReads = toServer.Reader.AsStream();
        serverWrites = toClient.Writer.AsStream();
        serverRun = McpCommand.RunAsync([], serverReads, serverWrites, log, CancellationToken.None);
    }

    public static FixtureStore Store { get; } = FixtureStore.Locate(AppContext.BaseDirectory);

    public McpClient Client => client ?? throw new InvalidOperationException("the harness has not connected");

    [GeneratedRegex(@"(?i)\b[a-z]:/", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex DriveRooted { get; }

    [GeneratedRegex(@"; argument (?<name>""(?:[^""\\]|\\.)*"")", RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
    private static partial Regex NamedArgument { get; }

    /// <summary>Starts the server in process; its log lines go to <paramref name="log"/>, or nowhere.</summary>
    public static async Task<McpHarness> StartAsync(TextWriter? log = null)
    {
        McpHarness harness = new(log ?? TextWriter.Null);
        bool connected = false;
        try
        {
            harness.client = await McpClient.CreateAsync(new StreamClientTransport(harness.requests, harness.responses), cancellationToken: TestContext.Current.CancellationToken).ConfigureAwait(false);
            connected = true;
            return harness;
        }
        finally
        {
            if (!connected)
            {
                await harness.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    public static string BuildDir(string name)
    {
        string parity = Path.Join(Store.MidsDirectory, "builds", name);
        return Directory.Exists(parity) ? parity : Path.Join(Store.MidsDirectory, "regressions", name);
    }

    /// <summary>The tool error the server sends for a code, an argument and an expected file or value.</summary>
    public static string Error(string code, string? argument = null, string? value = null, string? expected = null)
    {
        return ToolErrorText.Compose(code, argument is null ? null : new ToolArgument(argument, value), expected);
    }

    /// <summary>Fails when a tool's text holds the user-profile folder, the repository's data folder or a drive-rooted path, once the client's own values are taken out.</summary>
    public static void AssertNoServerPath(string text, IEnumerable<string> sent)
    {
        string rest = sent.Where(value => value.Length > 1).OrderByDescending(value => value.Length).Aggregate(text, (current, value) => current
            .Replace(JsonSerializer.Serialize(value)[1..^1], string.Empty, StringComparison.Ordinal)
            .Replace(value, string.Empty, StringComparison.Ordinal));
        string slashed = rest.Replace(@"\\", "/", StringComparison.Ordinal).Replace('\\', '/');
        Assert.DoesNotContain(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile).Replace('\\', '/'), slashed, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(Path.Join(Store.RepositoryRoot, "data").Replace('\\', '/'), slashed, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotMatch(DriveRooted, slashed);
    }

    public async Task<CallToolResult> CallAsync(string tool, params (string Name, object Value)[] arguments)
    {
        Dictionary<string, object?> named = arguments.ToDictionary(item => item.Name, object? (item) => item.Value, StringComparer.Ordinal);
        CallToolResult result = await Client.CallToolAsync(tool, named, cancellationToken: TestContext.Current.CancellationToken).ConfigureAwait(false);

        // Security rule 3: neither a result nor a tool error carries a path the client did not send, for every call a test makes.
        AssertNoServerPath(TextOf(result), [.. arguments.SelectMany(item => Strings(JsonSerializer.SerializeToNode(item.Value)))]);
        await AssertNamedArgumentIsTheToolsAsync(tool, result).ConfigureAwait(false);
        return result;
    }

    /// <summary>
    /// Fails when a refusal names an argument, and so tells the client to send it, that the tool's published input schema
    /// does not list. An argument refused because the tool does not take it is the client's own name, so it is left out.
    /// </summary>
    public async Task AssertNamedArgumentIsTheToolsAsync(string tool, CallToolResult result)
    {
        string text = TextOf(result);
        Match named = NamedArgument.Match(text);
        if (result.IsError != true || !named.Success || text.Contains("; expected nothing", StringComparison.Ordinal))
        {
            return;
        }

        schemas ??= (await Client.ListToolsAsync(cancellationToken: TestContext.Current.CancellationToken).ConfigureAwait(false)).ToDictionary(listed => listed.Name, listed => listed.JsonSchema, StringComparer.Ordinal);
        string argument = JsonSerializer.Deserialize<string>(named.Groups["name"].Value)!.Split('.')[0].Split('[')[0];
        Assert.True(schemas[tool].GetProperty("properties").TryGetProperty(argument, out _), $"{tool} names {argument}, which its schema does not list: {text}");
    }

    public async Task<JsonNode> CallJsonAsync(string tool, params (string Name, object Value)[] arguments)
    {
        CallToolResult result = await CallAsync(tool, arguments).ConfigureAwait(false);
        Assert.NotEqual(true, result.IsError);
        return JsonNode.Parse(TextOf(result)) ?? throw new InvalidDataException("the tool returned JSON null");
    }

    public async Task<string> CallErrorAsync(string tool, params (string Name, object Value)[] arguments)
    {
        CallToolResult result = await CallAsync(tool, arguments).ConfigureAwait(false);
        Assert.True(result.IsError);

        // The server answers every failure itself, so the SDK's own prefix and generic line never appear.
        string text = TextOf(result);
        Assert.DoesNotContain("An error occurred invoking", text, StringComparison.Ordinal);

        // A code a tool raises with no row in ErrorCodeTable would arrive as E232; the calls that mean an E232 build it directly.
        Assert.False(text.StartsWith(ErrorCodes.E232 + ":", StringComparison.Ordinal), text);
        return text;
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (client is not null)
            {
                await client.DisposeAsync().ConfigureAwait(false);
            }
        }
        finally
        {
            await requests.DisposeAsync().ConfigureAwait(false);
            await responses.DisposeAsync().ConfigureAwait(false);
            await serverReads.DisposeAsync().ConfigureAwait(false);
            await serverWrites.DisposeAsync().ConfigureAwait(false);
        }

        // The pipes closed under the server, which is how a client ends the session; how it ends is not under test here.
        await Task.WhenAny(serverRun).ConfigureAwait(false);
    }

    private static IEnumerable<string> Strings(JsonNode? node)
    {
        return node switch
        {
            JsonObject members => members.SelectMany(member => Strings(member.Value)),
            JsonArray items => items.SelectMany(Strings),
            JsonValue value when value.TryGetValue(out string? text) => [text],
            _ => [],
        };
    }

    private static string TextOf(CallToolResult result)
    {
        return result.Content.OfType<TextContentBlock>().Single().Text;
    }
}
