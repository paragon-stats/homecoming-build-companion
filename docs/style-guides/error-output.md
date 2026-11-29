# Rule: Diagnostic and error-output standard

**Status:** MUST. Applies to every error message, warning, log line, validator violation, or user-facing diagnostic emitted by tools in this project.

A useful error message lets the reader fix the problem without re-running the tool to gather more context. A useless error message just signals that something failed.

## Required content

Every diagnostic message includes:

1. **Rule ID or error code** — stable identifier the reader can search and cite. Format: `H-<DOMAIN>-<NN>` for hard rules, `P-<DOMAIN>-<NN>` for preference rules, `E<NN>` for non-rule tool errors.
2. **What failed** — the specific check or operation that did not succeed, in concrete terms.
3. **Expected vs. actual** — what the tool needed and what it found, both as concrete values.
4. **Location** — file path, line number, power name, slot level, or whatever pinpoints where the problem is.
5. **Smallest concrete corrective action** — one sentence telling the reader what to change.

## Format

Diagnostic output is **machine-parseable structured first**, human-readable derived. Default machine format:

```text
{path}:{line}:{column}: {severity}: {rule_id}: {message}
```

Examples:

```text
build.json:42:1: error: H-SLOT-001: total added slots (74) exceeds cap (67); remove 7 slots from one or more powers
build.json:18:1: warning: P-SLOT-001: attack "Crushing Blow" slot 2 has Dmg/Rchg piece; expected an Acc-bearing piece
build.json:91:1: warning: P-IO-002: Steadfast Protection: Resistance/+Defense unique not slotted; expected in any resistance toggle
```

`coh-engine validate` accepts `--format json` to emit structured violations:

```json
{
  "rule_id": "H-SLOT-001",
  "severity": "error",
  "path": "build.json",
  "line": 42,
  "column": 1,
  "message": "total added slots (74) exceeds cap (67)",
  "fix": "remove 7 slots from one or more powers",
  "expected": 67,
  "actual": 74
}
```

## Command lines and inputs

A command line a command does not take prints the command's usage line, then one coded line, and exits 2.
The line says what is wrong and the fix the parser knows: an unknown argument lists the options, a missing value names the option, a bad choice lists the choices:

```text
coh-engine chain: error: E230: argument --stance: invalid choice: 'side'; choose one of melee, ranged, hybrid, all
```

`coh-engine <command> --help` (or `-h`) prints that command's usage line on standard output and exits 0, for every command.

A path the user names that does not exist is `E164: <argument> '<path>' does not exist; ...`, and a `.mbd` given where a dump directory is needed is `E180`.
A directory given where a file is needed is `E164: <argument> '<path>' is a directory, not a file; ...`.
The path is printed as the user or the MCP client typed it, separators included.
Only the in-process tests of `chain` give it a working directory, which is joined to a relative path before the check, so their messages show the joined path.
Every command and tool checks the build and shared dump paths through `BuildPaths` before it reads a file, and a `.mbd` is known by its extension in any letter case.

An input a command cannot read is worded once, by `InputErrors`, for every command.
A file that is missing or cannot be opened is `E72: cannot read ...`; a file that is not UTF-8, not JSON or of the wrong shape is `E72: an input is missing a key or holds the wrong shape ...`.
A message that already starts with its own code is kept as it is, whatever the exception that carries it.
On the command line the file is named by its path.

An MCP tool error, and a tool error `ask` sends a model, is built from fixed text only, as [MCP rule 5](mcp-server.md#rules) sets out:

```text
E164: a path the tool needs was not given, does not exist, or is a directory where a file is needed; argument "buildDir" is "no-such-build"; give buildDir as an existing Mids dump directory ...
```

The code's summary and fix come from `ErrorCodeTable`, the argument's name and value are the client's own written as JSON string literals, and an expected file or value is one of a fixed list.
The form of each part is set out in [the MCP server reference](../engine/mcp-server.md#errors).
The engine's message, which the command line prints, is never sent.
A tool argument that is missing, is not one the tool takes, or is not of the type its schema gives is `E231`.
A file a command cannot write is worded as a write failure, never as "cannot read": `E192` for the `extract-canonical` target, `E214` for `source-manifest`, `E224` for `patch-notes`.

## Line endings

Every line a command writes ends with `\n` on every platform, Windows included: standard output, standard error, and every file it writes.
No command writes `\r\n`, whatever the writer it is given would otherwise use; a JSON writer is given `NewLine = "\n"`, and text files go through `TextFile`, which writes the text as given.
The tests compare a command's output with its captures byte for byte, through writers whose own line ending is `\r\n`.
A line that ends any other way fails them (`CliCapture`, `ChainCaptures`, `CliRunnerTests`).
The files `extract-canonical`, `patch-notes` and `source-manifest` write are checked for `\r` (`CanonicalExtractCommandTests`, `PatchNotesCommandTests`, `SourceManifestTests`).

## Severity levels

- **error** — invariant violation. Build is invalid until fixed. Validator exits 1.
- **warning** — preference violation. Build is valid but suboptimal. Validator exits 2 if no errors and any warnings; exits 0 if no warnings either.
- **info** — observation, no action required. Reserved for stats and summaries.

Severity escalation rule: a fixable preference miss is a **warning**.
A claim that doesn't match content (e.g. `build_goal: soft-cap-defense` but build only reaches 38% defense) is a warning unless explicitly upgraded by user-configured strictness.

## Tone

- Direct factual statements only.
- No emojis, no exclamation marks, no praise tokens, no "perhaps" or "maybe" hedging unless expressing genuine uncertainty.
- "Found 3 violations." — yes. "Oops! Looks like there might be a few issues!" — no.
- "Slot 3 of 'Crushing Blow' has no enhancement." — yes. "It seems the slot might be empty." — no.

When uncertain about a diagnostic (e.g. canonical data is missing the expected field), say so explicitly:

```text
build.json:54:1: info: E07: cannot verify P-GOAL-001 (soft-cap-defense reach) — build math support not yet implemented
```

## Suppression

No tool offers a way to suppress a diagnostic: there is no ignore option and no suppression comment.
A finding is fixed in the build.

## Reference

This page is the project's error-output contract.
What a message may carry, such as no secret and no path the caller did not supply, is set by [the security baseline](security.md).
