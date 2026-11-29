using System.Text.Json;

using CohEngine.Core.Diagnostics;

namespace CohEngine.Mcp;

/// <summary>
/// Checks a call's arguments against the tool's published input schema before the SDK binds them, so a missing argument,
/// one the tool does not have, or one of the wrong JSON type is an <c>E231</c> that names it, never the SDK's generic error.
/// </summary>
internal static class ToolArgumentCheck
{
    /// <summary>Refuses arguments the schema does not allow.</summary>
    /// <param name="schema">The tool's input schema: an object schema with <c>properties</c> and <c>required</c>.</param>
    /// <param name="arguments">The arguments as the client sent them, or null for none.</param>
    /// <exception cref="EngineException">E231, naming the first argument the schema refuses.</exception>
    public static void Require(JsonElement schema, IDictionary<string, JsonElement>? arguments)
    {
        Members(string.Empty, schema, [.. arguments ?? new Dictionary<string, JsonElement>(StringComparer.Ordinal)]);
    }

    private static void Members(string prefix, JsonElement schema, List<KeyValuePair<string, JsonElement>> members)
    {
        JsonElement properties = schema.TryGetProperty("properties", out JsonElement declared) ? declared : default;
        string? missing = Required(schema).FirstOrDefault(name => !members.Exists(member => string.Equals(member.Key, name, StringComparison.Ordinal)));
        if (missing is not null)
        {
            throw Refused(prefix + missing, ErrorCodeTable.Required);
        }

        foreach ((string name, JsonElement value) in members)
        {
            JsonElement property = properties.ValueKind == JsonValueKind.Object && properties.TryGetProperty(name, out JsonElement found)
                ? found
                : throw Refused(prefix + name, ErrorCodeTable.NoSuchArgument);
            Value(prefix + name, value, property);
        }
    }

    private static void Value(string name, JsonElement value, JsonElement schema)
    {
        List<string> types = [.. Types(schema)];
        if (!types.Exists(type => Fits(type, value)))
        {
            throw Refused(name, "a JSON " + string.Join(" or ", types));
        }

        if (value.ValueKind == JsonValueKind.Object)
        {
            Members(name + ".", schema, [.. value.EnumerateObject().Select(member => KeyValuePair.Create(member.Name, member.Value))]);
        }
    }

    private static IEnumerable<string> Required(JsonElement schema)
    {
        return schema.TryGetProperty("required", out JsonElement required) ? required.EnumerateArray().Select(name => name.GetString() ?? string.Empty) : [];
    }

    // "type" is one name or a list of names.
    private static IEnumerable<string> Types(JsonElement schema)
    {
        JsonElement type = schema.GetProperty("type");
        return type.ValueKind == JsonValueKind.Array ? type.EnumerateArray().Select(name => name.GetString() ?? string.Empty) : [type.GetString() ?? string.Empty];
    }

    private static bool Fits(string type, JsonElement value)
    {
        return type switch
        {
            "string" => value.ValueKind == JsonValueKind.String,
            "null" => value.ValueKind == JsonValueKind.Null,
            "object" => value.ValueKind == JsonValueKind.Object,

            // A number the binder cannot hold as a double, such as 1e400, is refused here rather than by the binder.
            "number" => value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out double number) && double.IsFinite(number),
            _ => false,
        };
    }

    private static EngineException Refused(string name, string expected)
    {
        return new EngineException($"{ErrorCodes.E231}: argument {name}: expected {expected}") { Argument = name, Expected = expected };
    }
}
