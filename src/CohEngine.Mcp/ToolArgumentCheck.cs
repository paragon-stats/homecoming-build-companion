using System.Globalization;
using System.Text.Json;

using CohEngine.Core.Diagnostics;

namespace CohEngine.Mcp;

/// <summary>
/// Checks a call's arguments against the tool's published input schema before the SDK binds them, so a missing argument,
/// one the schema does not allow, or one of the wrong JSON type is an <c>E231</c> that names it, never the SDK's generic
/// error. It reads <c>type</c> (every JSON Schema type, one or a list; none allows any value), <c>properties</c>,
/// <c>required</c>, <c>additionalProperties</c> and <c>items</c>. A type name it does not know fails closed.
/// </summary>
internal static class ToolArgumentCheck
{
    /// <summary>Refuses arguments the schema does not allow.</summary>
    /// <param name="schema">The tool's input schema: an object schema.</param>
    /// <param name="arguments">The arguments as the client sent them, or null for none.</param>
    /// <exception cref="EngineException">E231, naming the first argument the schema refuses.</exception>
    public static void Require(JsonElement schema, IDictionary<string, JsonElement>? arguments)
    {
        Members(string.Empty, schema, [.. arguments ?? new Dictionary<string, JsonElement>(StringComparer.Ordinal)]);
    }

    private static void Members(string prefix, JsonElement schema, List<KeyValuePair<string, JsonElement>> members)
    {
        JsonElement properties = Keyword(schema, "properties", JsonValueKind.Object);
        string? missing = Required(schema).FirstOrDefault(name => !members.Exists(member => string.Equals(member.Key, name, StringComparison.Ordinal)));
        if (missing is not null)
        {
            throw Refused(prefix + missing, ErrorCodeTable.Required);
        }

        foreach ((string name, JsonElement value) in members)
        {
            if (properties.ValueKind == JsonValueKind.Object && properties.TryGetProperty(name, out JsonElement property))
            {
                Value(prefix + name, value, property);
            }
            else if (!Open(schema))
            {
                throw Refused(prefix + name, IsMemberOfOptions(prefix, properties, name) ? ErrorCodeTable.MemberOfOptions : ErrorCodeTable.NoSuchArgument);
            }
        }
    }

    private static void Value(string name, JsonElement value, JsonElement schema)
    {
        List<string> types = [.. Types(schema)];
        if (types.Count > 0 && !types.Exists(type => Fits(type, value)))
        {
            string phrase = "a JSON " + string.Join(" or ", types);
            throw Refused(name, ErrorCodeTable.ExpectedValues.Contains(phrase) ? phrase : ErrorCodeTable.SchemaType);
        }

        if (value.ValueKind == JsonValueKind.Object)
        {
            Members(name + ".", schema, [.. value.EnumerateObject().Select(member => KeyValuePair.Create(member.Name, member.Value))]);
        }

        JsonElement items = Keyword(schema, "items", JsonValueKind.Object);
        if (value.ValueKind == JsonValueKind.Array && items.ValueKind == JsonValueKind.Object)
        {
            int index = 0;
            foreach (JsonElement item in value.EnumerateArray())
            {
                Value(string.Create(CultureInfo.InvariantCulture, $"{name}[{index++}]"), item, items);
            }
        }
    }

    // A keyword's value when it has the kind asked for; otherwise the default element, of kind Undefined.
    private static JsonElement Keyword(JsonElement schema, string keyword, JsonValueKind kind)
    {
        return schema.ValueKind == JsonValueKind.Object && schema.TryGetProperty(keyword, out JsonElement found) && found.ValueKind == kind ? found : default;
    }

    // Members the schema does not list are allowed only when additionalProperties is left out or true.
    private static bool Open(JsonElement schema)
    {
        return schema.ValueKind == JsonValueKind.Object && (!schema.TryGetProperty("additionalProperties", out JsonElement extra) || extra.ValueKind == JsonValueKind.True);
    }

    // At the top level, a name the options argument lists as a member, such as the chain tool's stance.
    private static bool IsMemberOfOptions(string prefix, JsonElement properties, string name)
    {
        JsonElement members = prefix.Length == 0 && properties.ValueKind == JsonValueKind.Object && properties.TryGetProperty("options", out JsonElement options)
            ? Keyword(options, "properties", JsonValueKind.Object)
            : default;
        return members.ValueKind == JsonValueKind.Object && members.TryGetProperty(name, out _);
    }

    private static IEnumerable<string> Required(JsonElement schema)
    {
        JsonElement required = Keyword(schema, "required", JsonValueKind.Array);
        return required.ValueKind == JsonValueKind.Array ? required.EnumerateArray().Select(name => name.ValueKind == JsonValueKind.String ? name.GetString()! : name.GetRawText()) : [];
    }

    // "type" is one name or a list of names; a schema without it allows any value, and any other form of it fails closed.
    private static IEnumerable<string> Types(JsonElement schema)
    {
        if (schema.ValueKind != JsonValueKind.Object || !schema.TryGetProperty("type", out JsonElement type))
        {
            return [];
        }

        return type.ValueKind switch
        {
            JsonValueKind.String => [type.GetString()!],
            JsonValueKind.Array => type.EnumerateArray().Select(name => name.ValueKind == JsonValueKind.String ? name.GetString()! : name.GetRawText()),
            _ => [type.GetRawText()],
        };
    }

    private static bool Fits(string type, JsonElement value)
    {
        return type switch
        {
            "string" => value.ValueKind == JsonValueKind.String,
            "null" => value.ValueKind == JsonValueKind.Null,
            "object" => value.ValueKind == JsonValueKind.Object,
            "array" => value.ValueKind == JsonValueKind.Array,
            "boolean" => value.ValueKind is JsonValueKind.True or JsonValueKind.False,

            // A number the binder cannot hold as a double, such as 1e400, is refused here rather than by the binder.
            "number" => value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out double number) && double.IsFinite(number),
            "integer" => value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out double whole) && double.IsFinite(whole) && double.IsInteger(whole),
            _ => false,
        };
    }

    private static EngineException Refused(string name, string expected)
    {
        return new EngineException($"{ErrorCodes.E231}: argument {name}: expected {expected}") { Argument = name, Expected = expected };
    }
}
