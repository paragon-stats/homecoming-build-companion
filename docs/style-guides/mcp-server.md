# MCP tool rules

These rules apply to every tool the MCP server publishes and to every tool `ask` offers a model.
Each rule names its source and the check that enforces it here, or says "review only" when nothing checks it.
The commands that check a change before it is called done are in [AGENTS.md](../../AGENTS.md).
The tools, their inputs and their results are described in [the MCP server reference](../engine/mcp-server.md); the security rules they share with the CLI are in [the security baseline](security.md).

## Rules

| # | Rule | Source | Enforced by |
| --- | --- | --- | --- |
| 1 | A refused request is a tool error (`isError: true`) whose text names the problem and the fix the model can act on; it is never a protocol error. | MCP specification 2026-07-28, Tools, "Error Handling": input validation and business logic errors are tool execution errors, so the model can self-correct. Anthropic, "Writing effective tools for agents": error responses communicate "specific and actionable improvements". | Yes. One call-tool filter, `ToolErrorFilter`, checks every call's arguments against the tool's input schema and answers every failure, argument binding included, with a tool error. A missing argument, one the tool does not take and one of the wrong JSON type are `E231`, naming the argument and what was expected; the check reads the schema the tool publishes, in which `additionalProperties` is false (`ToolArgumentCheckTests`). The filter cannot throw: if the text or the log line cannot be written, the client gets `E232`'s fixed text. Only what the SDK answers before or instead of the filter is a protocol error: an unknown tool, as the specification says, a `tools/call` whose parameters the SDK cannot read, and a call the client cancelled (`ToolErrorTextTests`, `ToolTests`, `StdioToolErrorTests`). |
| 2 | Every tool declares `readOnlyHint: true` and `openWorldHint: false`. | MCP specification 2026-07-28, schema, `ToolAnnotations`: `readOnlyHint` defaults to false and `openWorldHint` to true, so a tool that leaves them out claims to write and to reach the outside world. The same page says annotations are hints that a client must not trust from an untrusted server. | Yes. All nine tools set `ReadOnly = true` and `OpenWorld = false` in `EngineTools.cs`, and `ToolTests` reads both published hints of every tool. |
| 3 | Every tool's published input schema is pinned by a fixture under `tests/fixtures/mcp/`, and a test compares the whole schema. | MCP specification 2026-07-28, Tools: `inputSchema` must be a valid JSON Schema object. OWASP MCP Security Cheat Sheet: "Use strict JSON Schema for tool parameters." | Yes. Each tool is pinned by `tests/fixtures/mcp/<tool>-input-schema.json`, and `ToolTests` compares the whole published schema and fails when a tool has no fixture. |
| 4 | Each tool has one description, written once and used by both the MCP server and `ask`, of three or more sentences that say what the tool does, when to use it and when not to. | Anthropic, "Define tools": "Aim for at least 3–4 sentences for each tool description" and say "When it should be used (and when it shouldn't)". Anthropic, "Writing effective tools for agents": describe a tool as you would to a new hire. | Yes. `ToolDescriptions` holds each description once; the server, `ask` and [the reference page](../engine/mcp-server.md#tool-descriptions) use it, and `ToolDescriptionTests` checks all three, the sentence count and the when-not-to-use sentence. |
| 5 | A tool error is built only from text the server controls: the code, its fixed summary and fix from `ErrorCodeTable`, the client's own argument as sent, and a fixed expected file name or value. The engine's message, system text, the server's paths and working directory, exception names and stack traces are never sent. | MCP specification 2026-07-28, Tools, "Error Handling": a tool error carries feedback the model can act on. C# SDK 2.4.0 sends any exception other than `McpException` as a generic line "to avoid leaking sensitive information". CWE-209: give the caller a minimal message and keep the detail on the server. | Yes. `ToolErrorText` takes a code, an argument and an expected file or value, and no message. The argument's name and value are JSON string literals of printable ASCII, cut at 200 characters before they are read further, so a value cannot end its quoting or add a clause (`ToolErrorTextTests`). `ErrorCodeTable` holds a row for each code a tool can raise and a code with no row is sent as `E232`; every tool error the tool tests receive is checked not to be an `E232` they did not ask for (`McpHarness`). `StdioToolErrorTests` runs every tool's failures over the real stdio server under a folder named with a marker, spaces, a comma and a quote, proves each call's code, and finds no path but the client's own. The server's log on standard error holds, by default, only the tool, the code and the exception type; the full exception is written only under `coh-engine mcp --log-detail`, and every log line is one line of printable ASCII (`StdioToolErrorTests`). Every call the tool tests make, success or error, is checked to carry no user-profile folder, data folder or drive-rooted path but the client's own, and every argument a refusal names is checked to be one the tool's schema lists (`McpHarness`). `data_version` is a hash, not a path. A result for an input no test sends: review only. |
| 6 | Tool output is data, never instructions: a tool returns typed fields, and text read from data files is returned as a value, never as guidance to the model. | OWASP MCP Security Cheat Sheet: "Treat every tool response as untrusted data". Anthropic, "Mitigating the risk of prompt injections in browser use": injected instructions hide "within the content that AI models process". MCP specification 2026-07-28, Tools, "Security Considerations": servers sanitize tool outputs. | Results are records serialized through the source-generated `McpJsonContext`, so their field names are fixed. Names and text taken from data files pass through as values: review only. |

## Known gaps

- Rule 5: by default the detail of a tool error is not kept anywhere.
  The operator switches on `--log-detail` in their own MCP client, or runs the matching `coh-engine` command, whose errors keep the full message and paths.
- Rule 1: C# SDK 2.4.0 rejects some calls before the filter runs, so they are protocol errors, each pinned by `StdioToolErrorTests`.
  It answers `-32603` for an escaped lone surrogate, such as `"\udc00"`, in a value or an argument's name; for `arguments` given as a string or an array; and for a call with no tool name.
  It answers `-32700` for JSON nested deeper than its parser takes, about 64 levels.
  Every binding failure the filter can see is a tool error.
  Every lone surrogate that does reach a tool error, as in `ask`, is sent as U+FFFD.
- Rule 1: which codes a tool can raise was traced through the code by hand; no check finds a new `throw` on a tool path.
  A code with no row is still sent safely, as `E232`.
- Rule 5: an `E232`, a failure the server does not describe, tells the model only to call again or ask the operator.
- Rule 5: the path check covers only the inputs the tool tests send.
  It finds a path only as the user-profile folder, the repository's `data` folder or a drive-rooted path, once the client's own values are taken out.
  A server path in another form, such as a UNC path or a relative path, and any input no test sends: review only.

## Sources

- Model Context Protocol specification, revision 2026-07-28, "Tools": <https://modelcontextprotocol.io/specification/2026-07-28/server/tools>
- Model Context Protocol specification, revision 2026-07-28, "Schema Reference", `ToolAnnotations`: <https://modelcontextprotocol.io/specification/2026-07-28/schema>
- OWASP Cheat Sheet Series, "MCP Security Cheat Sheet": <https://cheatsheetseries.owasp.org/cheatsheets/MCP_Security_Cheat_Sheet.html>
- Anthropic, "Writing effective tools for agents — with agents": <https://www.anthropic.com/engineering/writing-tools-for-agents>
- Anthropic, Claude documentation, "Define tools": <https://platform.claude.com/docs/en/agents-and-tools/tool-use/define-tools>
- Anthropic, "Mitigating the risk of prompt injections in browser use": <https://www.anthropic.com/research/prompt-injection-defenses>
- MITRE, "2025 CWE Top 25 Most Dangerous Software Weaknesses": <https://cwe.mitre.org/top25/archive/2025/2025_cwe_top25.html>
- MITRE, "CWE-209: Generation of Error Message Containing Sensitive Information": <https://cwe.mitre.org/data/definitions/209.html>
- Model Context Protocol specification, revision 2026-07-28, "stdio" transport: <https://modelcontextprotocol.io/specification/2026-07-28/basic/transports/stdio>
- Model Context Protocol C# SDK, v2.4.0, `McpServerImpl.CreateToolCallErrorResult` and `docs/concepts/filters.md`, "Error handling": <https://github.com/modelcontextprotocol/csharp-sdk/tree/v2.4.0>
