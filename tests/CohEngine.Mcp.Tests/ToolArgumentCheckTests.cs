using System.Text.Json;

using CohEngine.Core.Diagnostics;

using ModelContextProtocol.Client;

namespace CohEngine.Mcp.Tests;

public sealed class ToolArgumentCheckTests
{
    [Theory]
    [InlineData("boolean", "true")]
    [InlineData("boolean", "false")]
    [InlineData("integer", "3")]
    [InlineData("integer", "3.0")]
    [InlineData("array", "[1, \"a\"]")]
    [InlineData("number", "2.5")]
    [InlineData("null", "null")]
    public void Every_json_schema_type_takes_its_own_values(string type, string value)
    {
        Require("{\"type\":\"object\",\"properties\":{\"a\":{\"type\":" + JsonSerializer.Serialize(type) + "}},\"additionalProperties\":false}", "a", value);
    }

    [Theory]
    [InlineData("boolean", "1", "a JSON boolean")]
    [InlineData("integer", "2.5", "a JSON integer")]
    [InlineData("array", "{}", "a JSON array")]
    [InlineData("string", "true", "a JSON string")]
    [InlineData("frobnicate", "1", ErrorCodeTable.SchemaType)]
    public void A_value_of_another_type_or_a_type_the_check_does_not_know_is_refused_with_a_clear_expected_value(string type, string value, string expected)
    {
        EngineException refusal = Assert.Throws<EngineException>(() => Require("{\"type\":\"object\",\"properties\":{\"a\":{\"type\":" + JsonSerializer.Serialize(type) + "}}}", "a", value));

        Assert.Equal(("a", expected), (refusal.Argument, refusal.Expected));
    }

    [Fact]
    public void A_type_keyword_that_is_neither_a_name_nor_a_list_fails_closed()
    {
        EngineException refusal = Assert.Throws<EngineException>(() => Require("""{"type":"object","properties":{"a":{"type":5}}}""", "a", "1"));

        Assert.Equal(("a", ErrorCodeTable.SchemaType), (refusal.Argument, refusal.Expected));
    }

    [Fact]
    public void An_array_item_is_checked_against_items()
    {
        Require("""{"type":"object","properties":{"a":{"type":"array","items":{"type":"string"}}}}""", "a", """["x", "y"]""");
        EngineException refusal = Assert.Throws<EngineException>(() => Require("""{"type":"object","properties":{"a":{"type":"array","items":{"type":"string"}}}}""", "a", """["x", 2]"""));

        Assert.Equal(("a[1]", "a JSON string"), (refusal.Argument, refusal.Expected));
    }

    [Fact]
    public void A_schema_without_type_takes_any_value_and_never_throws_key_not_found()
    {
        Require("""{"type":"object","properties":{"a":{"description":"anything"}}}""", "a", """{"b":1}""");
    }

    [Fact]
    public void A_schema_that_leaves_additional_properties_open_takes_an_unknown_member()
    {
        Require("""{"type":"object","properties":{}}""", "extra", "1");
    }

    [Fact]
    public async Task The_check_and_each_published_schema_agree_for_every_tool()
    {
        await using McpHarness harness = await McpHarness.StartAsync().ConfigureAwait(true);
        IList<McpClientTool> tools = await harness.Client.ListToolsAsync(cancellationToken: TestContext.Current.CancellationToken).ConfigureAwait(true);

        Assert.All(tools, tool =>
        {
            JsonElement schema = tool.ProtocolTool.InputSchema;
            JsonElement properties = schema.GetProperty("properties");
            Dictionary<string, JsonElement> fitting = properties.EnumerateObject().ToDictionary(property => property.Name, property => Sample(property.Value), StringComparer.Ordinal);

            // The server refuses an unknown argument, and every published schema says so.
            Assert.False(schema.GetProperty("additionalProperties").GetBoolean(), tool.Name);
            ToolArgumentCheck.Require(schema, fitting);
            Assert.Equal(ErrorCodeTable.NoSuchArgument, Assert.Throws<EngineException>(() => ToolArgumentCheck.Require(schema, new Dictionary<string, JsonElement>(fitting, StringComparer.Ordinal) { ["bogus"] = Parse("1") })).Expected);
            Assert.All(schema.TryGetProperty("required", out JsonElement required) ? required.EnumerateArray().Select(name => name.GetString()!) : [], name =>
            {
                Dictionary<string, JsonElement> without = new(fitting, StringComparer.Ordinal);
                without.Remove(name);
                Assert.Equal((name, ErrorCodeTable.Required), Refusal(schema, without));
            });
            Assert.All(properties.EnumerateObject(), property =>
            {
                Dictionary<string, JsonElement> wrong = new(fitting, StringComparer.Ordinal) { [property.Name] = Parse("[]") };
                Assert.Equal(property.Name, Refusal(schema, wrong).Argument);
            });
        });
    }

    private static (string? Argument, string? Expected) Refusal(JsonElement schema, Dictionary<string, JsonElement> arguments)
    {
        EngineException refusal = Assert.Throws<EngineException>(() => ToolArgumentCheck.Require(schema, arguments));
        return (refusal.Argument, refusal.Expected);
    }

    // A value of the property's first type: a string, a number or an empty object.
    private static JsonElement Sample(JsonElement property)
    {
        JsonElement types = property.GetProperty("type");
        string type = types.ValueKind == JsonValueKind.Array ? types[0].GetString()! : types.GetString()!;
        return Parse(type switch
        {
            "number" => "1",
            "object" => "{}",
            _ => "\"x\"",
        });
    }

    private static JsonElement Parse(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static void Require(string schema, string name, string value)
    {
        ToolArgumentCheck.Require(Parse(schema), new Dictionary<string, JsonElement>(StringComparer.Ordinal) { [name] = Parse(value) });
    }
}
