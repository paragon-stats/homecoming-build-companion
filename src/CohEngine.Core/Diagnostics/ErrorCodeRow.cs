namespace CohEngine.Core.Diagnostics;

/// <summary>What an error code tells an MCP client: fixed text the server wrote, never text taken from a failure.</summary>
/// <param name="Summary">One sentence on what the code means, with no semicolon.</param>
/// <param name="Fix">What the model can change and call again with, with no semicolon.</param>
/// <param name="Argument">The tool argument the code is always about, such as <c>options.standoff</c> for <c>E70</c>; null when it varies or there is none.</param>
/// <param name="Fixes">A fix for one argument, by the server's name for it, sent in place of <paramref name="Fix"/> when the failure names that argument; null when there are none.</param>
public sealed record ErrorCodeRow(string Summary, string Fix, string? Argument = null, IReadOnlyDictionary<string, string>? Fixes = null);
