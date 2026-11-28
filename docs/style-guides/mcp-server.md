# MCP tool rules

These rules apply to every tool the MCP server publishes and to every tool `ask` offers a model.
Each rule names its source and the check that enforces it here, or says "review only" when nothing checks it.
The commands that check a change before it is called done are in [AGENTS.md](../../AGENTS.md).
The tools, their inputs and their results are described in [the MCP server reference](../engine/mcp-server.md); the security rules they share with the CLI are in [the security baseline](security.md).

## Rules

| # | Rule | Source | Enforced by |
| --- | --- | --- | --- |
| 1 | A refused request is a tool error (`isError: true`) whose text names the problem and the fix the model can act on; it is never a protocol error. | MCP specification 2026-07-28, Tools, "Error Handling": input validation and business logic errors are tool execution errors, so the model can self-correct. Anthropic, "Writing effective tools for agents": error responses communicate "specific and actionable improvements". | Partly. An engine refusal becomes a tool error carrying the `E<NN>: <what>; <fix>` message (`ErrorTextTests`, `ToolTests`). A member of the wrong JSON type, or one the `chain` tool's `options` does not have, gets the SDK's generic `An error occurred invoking 'chain'.`, which names no fix. |
| 2 | Every tool declares `readOnlyHint: true` and `openWorldHint: false`. | MCP specification 2026-07-28, schema, `ToolAnnotations`: `readOnlyHint` defaults to false and `openWorldHint` to true, so a tool that leaves them out claims to write and to reach the outside world. The same page says annotations are hints that a client must not trust from an untrusted server. | Partly. All nine tools set `ReadOnly = true` in `EngineTools.cs`, and no test reads the published hint: review only. No tool sets the closed-world hint, so every tool publishes the default `openWorldHint: true`. |
| 3 | Every tool's published input schema is pinned by a fixture under `tests/fixtures/mcp/`, and a test compares the whole schema. | MCP specification 2026-07-28, Tools: `inputSchema` must be a valid JSON Schema object. OWASP MCP Security Cheat Sheet: "Use strict JSON Schema for tool parameters." | Partly. `chain` is pinned by `tests/fixtures/mcp/chain-input-schema.json` (`ToolTests`); the other eight tools are not. |
| 4 | Each tool has one description, written once and used by both the MCP server and `ask`, of three or more sentences that say what the tool does, when to use it and when not to. | Anthropic, "Define tools": "Aim for at least 3–4 sentences for each tool description" and say "When it should be used (and when it shouldn't)". Anthropic, "Writing effective tools for agents": describe a tool as you would to a new hire. | Not yet. The descriptions are written twice, in `EngineTools.cs` for the MCP server and in `EngineToolCatalog.cs` for `ask`, and the two differ. Each is one or two sentences, and none says when not to use the tool: review only. |
| 5 | No result or error carries a path the client did not supply, or any other machine-specific path. | OWASP MCP Security Cheat Sheet, data exfiltration through tool calls; CWE-200, rank 20 in the 2025 CWE Top 25. | Partly. A missing dump file is named by file name with the client's own `buildDir` and `midsDir`, and a dump file of the wrong shape is reported without its path (`ErrorTextTests`). `data_version` is a hash, not a path. Other result fields: review only. |
| 6 | Tool output is data, never instructions: a tool returns typed fields, and text read from data files is returned as a value, never as guidance to the model. | OWASP MCP Security Cheat Sheet: "Treat every tool response as untrusted data". Anthropic, "Mitigating the risk of prompt injections in browser use": injected instructions hide "within the content that AI models process". MCP specification 2026-07-28, Tools, "Security Considerations": servers sanitize tool outputs. | Results are records serialized through the source-generated `McpJsonContext`, so their field names are fixed. Names and text taken from data files pass through as values: review only. |

## Known gaps

- Rules 1 and 3: the server ignores unknown top-level arguments for every tool, so a misspelt argument is dropped without a tool error.
  The MCP specification's "Security Considerations" say servers must validate all tool inputs.
- Rule 2: the closed-world hint is missing on every tool, and the read-only hint is not tested.
- Rule 3: eight of the nine tool schemas are not pinned.
- Rule 4: two sets of descriptions, and none meets the length and when-not-to-use parts.

## Sources

- Model Context Protocol specification, revision 2026-07-28, "Tools": <https://modelcontextprotocol.io/specification/2026-07-28/server/tools>
- Model Context Protocol specification, revision 2026-07-28, "Schema Reference", `ToolAnnotations`: <https://modelcontextprotocol.io/specification/2026-07-28/schema>
- OWASP Cheat Sheet Series, "MCP Security Cheat Sheet": <https://cheatsheetseries.owasp.org/cheatsheets/MCP_Security_Cheat_Sheet.html>
- Anthropic, "Writing effective tools for agents — with agents": <https://www.anthropic.com/engineering/writing-tools-for-agents>
- Anthropic, Claude documentation, "Define tools": <https://platform.claude.com/docs/en/agents-and-tools/tool-use/define-tools>
- Anthropic, "Mitigating the risk of prompt injections in browser use": <https://www.anthropic.com/research/prompt-injection-defenses>
- MITRE, "2025 CWE Top 25 Most Dangerous Software Weaknesses": <https://cwe.mitre.org/top25/archive/2025/2025_cwe_top25.html>
