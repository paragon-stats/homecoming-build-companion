# MCP tool rules

These rules apply to every tool the MCP server publishes and to every tool `ask` offers a model.
Each rule names its source and the check that enforces it here, or says "review only" when nothing checks it.
The commands that check a change before it is called done are in [AGENTS.md](../../AGENTS.md).
The tools, their inputs and their results are described in [the MCP server reference](../engine/mcp-server.md); the security rules they share with the CLI are in [the security baseline](security.md).

## Rules

| # | Rule | Source | Enforced by |
| --- | --- | --- | --- |
| 1 | A refused request is a tool error (`isError: true`) whose text names the problem and the fix the model can act on; it is never a protocol error. | MCP specification 2026-07-28, Tools, "Error Handling": input validation and business logic errors are tool execution errors, so the model can self-correct. Anthropic, "Writing effective tools for agents": error responses communicate "specific and actionable improvements". | Partly. An engine refusal becomes a tool error carrying the `E<NN>: <what>; <fix>` message (`ErrorTextTests`, `ToolTests`). A member of the wrong JSON type, or one the `chain` tool's `options` does not have, gets the SDK's generic `An error occurred invoking 'chain'.`, which names no fix. |
| 2 | Every tool declares `readOnlyHint: true` and `openWorldHint: false`. | MCP specification 2026-07-28, schema, `ToolAnnotations`: `readOnlyHint` defaults to false and `openWorldHint` to true, so a tool that leaves them out claims to write and to reach the outside world. The same page says annotations are hints that a client must not trust from an untrusted server. | Yes. All nine tools set `ReadOnly = true` and `OpenWorld = false` in `EngineTools.cs`, and `ToolTests` reads both published hints of every tool. |
| 3 | Every tool's published input schema is pinned by a fixture under `tests/fixtures/mcp/`, and a test compares the whole schema. | MCP specification 2026-07-28, Tools: `inputSchema` must be a valid JSON Schema object. OWASP MCP Security Cheat Sheet: "Use strict JSON Schema for tool parameters." | Yes. Each tool is pinned by `tests/fixtures/mcp/<tool>-input-schema.json`, and `ToolTests` compares the whole published schema and fails when a tool has no fixture. |
| 4 | Each tool has one description, written once and used by both the MCP server and `ask`, of three or more sentences that say what the tool does, when to use it and when not to. | Anthropic, "Define tools": "Aim for at least 3–4 sentences for each tool description" and say "When it should be used (and when it shouldn't)". Anthropic, "Writing effective tools for agents": describe a tool as you would to a new hire. | Yes. `ToolDescriptions` holds each description once; the server, `ask` and [the reference page](../engine/mcp-server.md#tool-descriptions) use it, and `ToolDescriptionTests` checks all three, the sentence count and the when-not-to-use sentence. |
| 5 | No result or error carries a path the client did not supply, or any other machine-specific path. | OWASP MCP Security Cheat Sheet, data exfiltration through tool calls; CWE-200, rank 20 in the 2025 CWE Top 25. | Partly. Every tool error passes through `EngineTools.Guard`, where `ToolErrorPaths` replaces the paths as set out in [Paths in a tool error](#paths-in-a-tool-error) (`ToolErrorPathsTests`, `ErrorTextTests`). `data_version` is a hash, not a path. Result fields other than errors: review only. |
| 6 | Tool output is data, never instructions: a tool returns typed fields, and text read from data files is returned as a value, never as guidance to the model. | OWASP MCP Security Cheat Sheet: "Treat every tool response as untrusted data". Anthropic, "Mitigating the risk of prompt injections in browser use": injected instructions hide "within the content that AI models process". MCP specification 2026-07-28, Tools, "Security Considerations": servers sanitize tool outputs. | Results are records serialized through the source-generated `McpJsonContext`, so their field names are fixed. Names and text taken from data files pass through as values: review only. |

## Paths in a tool error

`ToolErrorPaths` reads the message one character at a time, with no regular expression, so no message or argument can make it time out or throw.

1. The paths the server knows are replaced first, as whole strings, longest first, in either separator and, on Windows, in any letter case.
   A space in them does not matter.
   A fully qualified client argument, resolved, and any path under it, keeps the client's spelling.
   An argument the system cannot resolve, such as one holding a NUL or longer than the system allows, is matched as typed.
   An argument rooted without a drive, such as `\data\b`, is matched as typed and never resolved, because resolving it would use the server's working directory.
   A relative argument is not matched at all; the message shows it as the client typed it.
   The server's repository and any path in it become `the server's <path inside it>`.
2. Any other absolute path is cut to its last segment.
   It starts at a drive root (`C:\`), a leading `\\`, or a `\` or `/` followed by a name.
   The character before it is not a letter, digit, underscore, separator or dot.
   It counts as a path only with two or more segments after its root; `/usr`, `/Arsenal` and `a:\b` are left as they are.
3. A path after a quote ends at the closing quote, so spaces inside it are part of it.
   Any other path ends at the first quote, comma, closing parenthesis or line break, or at a full stop or colon followed by white space or the end.
   It also ends at white space once its last segment has an extension, or when no separator follows the white space before one of those delimiters.
   So `C:\Program Files\Coh Engine\x.json is missing` loses the folders and keeps `x.json is missing`.
4. A semicolon always ends a path, so the fix after the last semicolon is never removed, and the leading code holds no path.

## Known gaps

- Rules 1 and 3: the server ignores unknown top-level arguments for every tool, so a misspelt argument is dropped without a tool error.
  The MCP specification's "Security Considerations" say servers must validate all tool inputs.
- Rule 5: a path the server does not know keeps its last segment, which is a folder name when the path names a folder.
  A rooted path of one segment, such as `C:\Users`, and a bare root are left whole.
  An unquoted path ends early at a folder name holding a comma, semicolon, quote or closing parenthesis, and the rest of that path shows.
  An unquoted folder path with no extension, followed by words and then a separator before the next delimiter, runs on to that separator.
  The words between are then lost.
  A relative path the client did not supply is not replaced.
  The result fields of a successful call are not scrubbed: review only.
- Rule 5: when the server cannot read its own working directory, `Directory.GetCurrentDirectory` throws while `Guard` looks for the server's repository.
  The client then gets the SDK's generic `An error occurred invoking '<tool>'.`

## Sources

- Model Context Protocol specification, revision 2026-07-28, "Tools": <https://modelcontextprotocol.io/specification/2026-07-28/server/tools>
- Model Context Protocol specification, revision 2026-07-28, "Schema Reference", `ToolAnnotations`: <https://modelcontextprotocol.io/specification/2026-07-28/schema>
- OWASP Cheat Sheet Series, "MCP Security Cheat Sheet": <https://cheatsheetseries.owasp.org/cheatsheets/MCP_Security_Cheat_Sheet.html>
- Anthropic, "Writing effective tools for agents — with agents": <https://www.anthropic.com/engineering/writing-tools-for-agents>
- Anthropic, Claude documentation, "Define tools": <https://platform.claude.com/docs/en/agents-and-tools/tool-use/define-tools>
- Anthropic, "Mitigating the risk of prompt injections in browser use": <https://www.anthropic.com/research/prompt-injection-defenses>
- MITRE, "2025 CWE Top 25 Most Dangerous Software Weaknesses": <https://cwe.mitre.org/top25/archive/2025/2025_cwe_top25.html>
