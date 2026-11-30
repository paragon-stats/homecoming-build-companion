namespace CohEngine.Mcp;

/// <summary>The client argument a tool error is about.</summary>
/// <param name="Name">The argument's name, such as <c>buildDir</c> or <c>options.stance</c>.</param>
/// <param name="Value">The value as the client sent it: a string's text, any other JSON value's own text; null when the client did not send it.</param>
internal sealed record ToolArgument(string Name, string? Value);
