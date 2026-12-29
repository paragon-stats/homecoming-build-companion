# Security baseline

Every change to the engine, its MCP server and the repository's scripts follows these rules.
Each rule names its source and the check that enforces it here, or says "review only" when nothing checks it.
To report a vulnerability, see [SECURITY.md](../../SECURITY.md).

## Rules

| # | Rule | Source | Enforced by |
| --- | --- | --- | --- |
| 1 | A path from a command line or a tool argument is made absolute and checked against an allowed root before anything is read or written under it. | CWE-22, rank 6 in the 2025 CWE Top 25; OWASP Top 10:2025 A01 Broken Access Control; OWASP MCP Security Cheat Sheet ("Restrict file system access to only required directories") | Partly. A zip entry that resolves outside the extraction folder is refused with `E191` (`CanonicalExtractCommandTests`). A patch-notes entry whose name would leave the output folder is refused with `E209` (`PatchNotesCommandTests`). CLI and MCP path arguments are made absolute but not checked against a root: review only, a known gap. |
| 2 | JSON is read and written only through source-generated types that name every member, and a type for untrusted input refuses members it does not have. | OWASP .NET Security Cheat Sheet ("deserialize into application-defined types"); Microsoft "Secure coding guidelines for .NET" ("Do not use binary formatters"); CWE-502, rank 15 | Source generation: `IL2026` and `IL3050` fail the build for reflection-based `JsonSerializer` calls in the projects marked `IsAotCompatible`. Refusing unknown members: only the MCP `chain` tool's `options` object (`JsonUnmappedMemberHandling.Disallow`, `ToolTests`). Eleven `JsonDocument` or `JsonNode` reads under `src/` are untyped: review only, a known gap. |
| 3 | No secret goes into a committed file, a log, a result file, a tool result or a model prompt. No real account, character or player name goes into what the public repository holds: a commit, a fixture, an image, an issue or a pull request. On the player's own computer names are normal data, and the product's files, screens and tool results may hold them. Nothing is sent to a cloud AI until the player has accepted a warning that says what is sent and to whom. An absolute user path goes into no log, result file, tool result or model prompt, with one exception: the local operator log that the operator switched on, `coh-engine mcp --log-detail` on standard error, may hold the full exception with its paths. A path never reaches a tool result, a result file, a model prompt or the default log, which holds only the tool, the code and the exception type. Every log line is escaped to one line. | Maintainer decision, 2026-12-29: the product runs on the player's computer with no central storage; CWE-200, rank 20; CWE-209 and the OWASP Error Handling Cheat Sheet: give the caller a minimal message and keep the detail on the server; OWASP Logging Cheat Sheet: "File paths" are listed under data that "may also need to be treated in some special manner before the event is recorded", and event data is sanitized against log injection, "e.g. carriage return (CR), line feed (LF) and delimiter characters"; MCP specification 2026-07-28, stdio transport: "The client MAY capture, forward, or ignore the server's stderr output", so the switch belongs in the operator's own client; OWASP .NET Security Cheat Sheet ("keep stack traces, credentials, and request details out of responses"); OWASP MCP Security Cheat Sheet ("Redact secrets and PII from logs") | An API key echoed by the provider is redacted (`AnthropicStreamingAndErrorTests`). A tool error the MCP server or `ask` sends is built from fixed text, the client's own argument and a fixed file name or value, never from the engine's message (`ToolErrorTextTests`, `StdioToolErrorTests`). The server's default log line holds no message and no path, the detail appears only under `--log-detail`, and a line break sent in a client value stays escaped in both (`StdioToolErrorTests`). Every tool call the MCP tests make, success or error, is checked to carry no user-profile folder, data folder or drive-rooted path but the client's own (`McpHarness.AssertNoServerPath`). `scripts/dev/check-banned-words.cs` refuses the names in `COH_BANNED_NAMES` in tracked files, in the `pre-commit` and `pre-push` hooks and the `build` workflow. Run-time output and model prompts otherwise: review only. |
| 4 | A secret is read from an environment variable or the operating system's secret store, never from a command-line argument or a committed file. | OWASP .NET Security Cheat Sheet ("Keep secrets out of source code and checked-in configuration") | `ask` reads its key from `ANTHROPIC_API_KEY`, `OPENAI_API_KEY` or `MISTRAL_API_KEY`; `--api-key-env` takes a variable name and refuses a key without echoing it (`AskHardeningTests`). Sonar `S2068` fails the build on a hard-coded credential. GitHub secret scanning with push protection is on for the repository. |
| 5 | A gate that cannot read, parse or hash its input refuses; it never passes by default. | OWASP Top 10:2025 A10 Mishandling of Exceptional Conditions | `scripts/ci/sonar-gate.cs` fails when an `Issues.json` is missing or is not SARIF (`--selftest` in the `build` workflow). `check-text-files.cs` fails on JSON or TOML it cannot parse. `RequiredCheckTests` fails on a workflow condition it cannot read. A new gate: review only. |
| 6 | A child process is started with an argument list and `UseShellExecute = false`, never through a shell. | CWE-78, rank 9; CWE-77, rank 23; OWASP Top 10:2025 A05 Injection | Sonar `S4036` fails the build when a literal command name is started from the `PATH`. Nothing reports a shell or a single argument string: review only. |
| 7 | Content is hashed with SHA-256, and no other algorithm, and a hash is written as lower-case hex. | OWASP Top 10:2025 A04 Cryptographic Failures | `CA5350` (SHA-1 and other weak algorithms), `CA5351` (MD5 and other broken algorithms) and Sonar `S4790` fail the build. SHA-384 and SHA-512 are not reported: review only. Lower-case hex: `DataVersionTests` and `CanonicalExtractCommandTests`; a new writer: review only. |

## Known gaps

- Rule 1: the CLI and the MCP tools accept any directory the caller names. The tools read only fixed file names inside it.
- Rule 2: the eleven untyped JSON reads, and the closed-type rule outside the `chain` tool's options.
- Rule 3: no warning before a cloud AI exists yet. `ask` sends the question and the tool results to the provider it is given, and the MCP server answers any client that starts it.
- Rule 3: two committed manifests hold absolute user-profile paths: `manifest.json` line 4, and `data/canonical/manifest.json` lines 5 and 11.
  `extract-canonical` writes the zip's path and the output folder as absolute paths, so the next extract writes them again.
- Rule 7: `data/canonical/manifest.json` and `NOTICE.md` still record the source archive's SHA-256 in upper-case hex, as the earlier extractor wrote it.
  `extract-canonical` compares the recorded hash without regard to case, so the committed data counts as current.
  The next data refresh writes the manifest's hash in lower case, and `NOTICE.md` is to be copied from it then.
  Rewriting it by hand now would leave the rest of that manifest as the earlier extractor wrote it, so it waits for the refresh.

## Checklists

CIS Control 16 and the EU Cyber Resilience Act are used as checklists only: they shape this baseline and [SECURITY.md](../../SECURITY.md), and no claim of conformance is made.

| Item | Where this repository meets it |
| --- | --- |
| CIS 16.2, CRA Annex I Part II (5) and (6): a process and a contact for vulnerability reports | [SECURITY.md](../../SECURITY.md), through GitHub private vulnerability reporting |
| CIS 16.4 and 16.5, CRA Annex I Part II (1): an inventory of third-party components, kept current | [dependencies.md](dependencies.md); the CycloneDX SBOM the `release` workflow attaches to each release; Dependabot |
| CIS 16.11: vetted modules for security components | Hashing through `System.Security.Cryptography` (rule 7) |
| CIS 16.12, CRA Annex I Part II (3): code-level security checks and regular tests | CodeQL on every pull request and weekly; SonarQube Cloud; the analyzers in [the C# guide](csharp.md) |
| CRA Annex I Part II (7): updates distributed securely | The `release` workflow cuts a signed tag and publishes the exe with its checksums and a build provenance attestation; [published releases and version tags are locked](../ci/github-rulesets/README.md#lock-releases-and-version-tags) |

## Sources

- OWASP Cheat Sheet Series, "DotNet Security Cheat Sheet": <https://cheatsheetseries.owasp.org/cheatsheets/DotNet_Security_Cheat_Sheet.html>
- OWASP Cheat Sheet Series, "MCP Security Cheat Sheet": <https://cheatsheetseries.owasp.org/cheatsheets/MCP_Security_Cheat_Sheet.html>
- OWASP Cheat Sheet Series, "Logging Cheat Sheet": <https://cheatsheetseries.owasp.org/cheatsheets/Logging_Cheat_Sheet.html>
- OWASP Cheat Sheet Series, "Error Handling Cheat Sheet": <https://cheatsheetseries.owasp.org/cheatsheets/Error_Handling_Cheat_Sheet.html>
- MITRE, "CWE-209: Generation of Error Message Containing Sensitive Information": <https://cwe.mitre.org/data/definitions/209.html>
- Model Context Protocol specification, revision 2026-07-28, "stdio" transport: <https://modelcontextprotocol.io/specification/2026-07-28/basic/transports/stdio>
- OWASP Top 10:2025: <https://top10.owasp.org/2025>
- MITRE, "2025 CWE Top 25 Most Dangerous Software Weaknesses": <https://cwe.mitre.org/top25/archive/2025/2025_cwe_top25.html>
- Microsoft Learn, "Secure coding guidelines for .NET": <https://learn.microsoft.com/en-us/dotnet/standard/security/secure-coding-guidelines>
- Center for Internet Security, "CIS Critical Security Control 16: Application Software Security": <https://www.cisecurity.org/controls/application-software-security>
- CIS Controls Assessment Specification, Control 16 safeguard list: <https://controls-assessment-specification.readthedocs.io/en/latest/control-16/>
- Regulation (EU) 2024/2847 (Cyber Resilience Act), Annex I Part II, vulnerability handling requirements: <https://eur-lex.europa.eu/eli/reg/2024/2847/oj/eng>
