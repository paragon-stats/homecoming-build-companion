using System.Text.RegularExpressions;

using ModelContextProtocol.Client;

namespace CohEngine.Mcp.Tests;

public sealed partial class ToolDescriptionTests
{
    public static TheoryData<string> Tools => [.. ToolDescriptions.All.Select(tool => tool.Tool)];

    [GeneratedRegex(@"(?<=\.) ", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex SentenceEnd { get; }

    [Fact]
    public async Task The_server_publishes_each_tool_with_its_one_description()
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);

        IList<McpClientTool> tools = await harness.Client.ListToolsAsync(cancellationToken: TestContext.Current.CancellationToken).ConfigureAwait(true);

        Assert.Equal(
            ToolDescriptions.All.Where(tool => !string.Equals(tool.Tool, "validate", StringComparison.Ordinal)).OrderBy(tool => tool.Tool, StringComparer.Ordinal),
            tools.Select(tool => (tool.Name, tool.Description)).OrderBy(tool => tool.Name, StringComparer.Ordinal));
    }

    [Fact]
    public void Ask_offers_each_dump_tool_with_the_same_description()
    {
        Assert.Equal(
            ToolDescriptions.All.Where(tool => !string.Equals(tool.Tool, "validate", StringComparison.Ordinal)),
            EngineToolCatalog.DumpTools.Select(tool => (tool.Name, tool.Description)));
    }

    [Theory]
    [MemberData(nameof(Tools))]
    public void A_description_has_three_or_more_sentences_and_says_when_not_to_use_the_tool(string tool)
    {
        string[] sentences = Sentences(Description(tool));

        Assert.True(sentences.Length >= 3, tool);
        Assert.Contains(sentences, sentence => sentence.Contains("Use it ", StringComparison.Ordinal));
        Assert.Contains(sentences, sentence => sentence.Contains("not use it", StringComparison.Ordinal) || sentence.StartsWith("Do not ", StringComparison.Ordinal));
    }

    [Theory]
    [MemberData(nameof(Tools))]
    public void The_reference_page_carries_each_description_one_sentence_a_line(string tool)
    {
        string[] page = File.ReadAllLines(Path.Join(McpHarness.Store.RepositoryRoot, "docs", "engine", "mcp-server.md"));
        int heading = Array.IndexOf(page, $"### `{tool}`");

        Assert.True(heading >= 0, tool);
        Assert.Equal(Sentences(Description(tool)), page.Skip(heading + 2).TakeWhile(line => line.Length > 0), StringComparer.Ordinal);
    }

    private static string Description(string tool)
    {
        return ToolDescriptions.All.Single(entry => string.Equals(entry.Tool, tool, StringComparison.Ordinal)).Description;
    }

    private static string[] Sentences(string description)
    {
        return SentenceEnd.Split(description);
    }
}
