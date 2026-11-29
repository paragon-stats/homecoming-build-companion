using System.Reflection;

using CohEngine.Core;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Console;

using ModelContextProtocol.Server;

namespace CohEngine.Mcp;

/// <summary>Runs the engine as a Model Context Protocol server.</summary>
public static class EngineMcpServer
{
    /// <summary>Serves the engine's tools until the client closes the connection.</summary>
    /// <param name="input">The stream to read requests from; null reads standard input.</param>
    /// <param name="output">The stream to write responses to; null writes standard output.</param>
    /// <param name="logDetail">Whether each tool failure's full exception is logged to standard error too.</param>
    /// <param name="cancellationToken">Stops the server.</param>
    /// <returns>A task that completes when the connection closes.</returns>
    public static async Task RunAsync(Stream? input, Stream? output, bool logDetail, CancellationToken cancellationToken)
    {
        ServiceCollection services = new();

        // Only the filter's lines are logged, all to standard error, one line each; the SDK's own categories stay silent.
        services.AddLogging(logging => logging
            .SetMinimumLevel(LogLevel.None)
            .AddFilter(typeof(ToolErrorFilter).FullName, LogLevel.Error)
            .AddConsole(console => console.LogToStandardErrorThreshold = LogLevel.Trace)
            .AddSimpleConsole(simple =>
            {
                simple.SingleLine = true;
                simple.ColorBehavior = LoggerColorBehavior.Disabled;
            }));

        // Tools are created from EngineTools' attributed methods with source-generated JSON metadata, and each published
        // schema says additionalProperties false, as the argument check enforces. One filter turns every tool failure into
        // a tool error built from fixed text; see ToolErrorFilter.
        McpServerToolCreateOptions toolOptions = new()
        {
            SerializerOptions = McpJsonContext.Default.Options,
            SchemaCreateOptions = new() { TransformOptions = new() { DisallowAdditionalProperties = true } },
        };
        IMcpServerBuilder builder = services
            .AddMcpServer(options => options.ServerInfo = new() { Name = "coh-engine", Version = EngineInfo.Version })
            .WithTools([.. typeof(EngineTools).GetMethods(BindingFlags.Public | BindingFlags.Static).Where(method => method.IsDefined(typeof(McpServerToolAttribute))).Select(method => McpServerTool.Create(method, target: null, toolOptions))])
            .WithRequestFilters(filters => filters.AddCallToolFilter(next => ToolErrorFilter.Wrap(next, logDetail)));
        _ = input is null || output is null ? builder.WithStdioServerTransport() : builder.WithStreamServerTransport(input, output);
        ServiceProvider provider = services.BuildServiceProvider();
        await using (provider.ConfigureAwait(false))
        {
            await provider.GetRequiredService<McpServer>().RunAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}
