# MCP server and `validate --expect`

`coh-engine mcp` serves the engine's numbers over the Model Context Protocol on standard input and output.
An agent that asks the server for a number gets the engine's answer instead of working it out from raw data.
`coh-engine validate --expect metric=value` checks a stated number against the engine and fails the command when it is wrong.
Both sit on the same code: the server's tools are thin calls into `CohEngine.Core`.

## Connect a client

The server speaks MCP over stdio.
Point the client at the CLI with the single argument `mcp`.
For a client that reads a `.mcp.json` file:

```json
{
  "mcpServers": {
    "coh-engine": {
      "command": "coh-engine",
      "args": ["mcp"]
    }
  }
}
```

Nothing but protocol messages is written to standard output.
The server ends when the client closes the connection.
`coh-engine mcp` takes one option, `--log-detail`; any other argument is a usage error (`E230`).

The server writes one line to standard error for each tool failure: the tool, the code the client was sent and the exception type.
For example: `coh-engine mcp: tool chain failed with E65 (EngineException)`.
The code is the failure's own, such as a rule identifier, even when the client was sent `E232`.
A rule the rule registry names and that has no row of its own is sent with a general rule row.
No input reaches that row today: the only rules a tool raises, `H-ENH-001` and `H-ENH-002`, have their own rows.
That line holds no message, no path and nothing the client sent.
With `coh-engine mcp --log-detail`, the same one line goes on to carry the full exception: its message, with the paths in it, and its stack trace.
The detail is escaped by the same JSON encoder as a tool error's echo, so every line is printable ASCII and a line break the client sent cannot start a line of its own.
The server registers no logger, so the SDK writes nothing to standard error.
The detail can name absolute paths on the server's machine, so switch it on only in your own MCP client's configuration: an MCP client may capture and keep a server's standard error.

The published build is a native AOT binary.
Tools are created from the attributed methods of one type with source-generated JSON metadata, and the server never scans assemblies.
Every tool's input schema says `"additionalProperties": false`, and the server refuses an argument the schema does not list.

## What every result carries

Each tool result has a `data_version` field: `sha256:` and 64 lowercase hex digits, or the text `unknown`.
It identifies the data files the answer was computed from, so two answers with the same `data_version` read identical files, and a claim can be re-checked later against them.

The hash covers these files, in this order, and nothing else:

- A directory counts as its own files (not its subdirectories), in ordinal name order, each as its name and the SHA-256 of its bytes.
- For every tool but `chain`: the shared dump directory (`midsDir`, or the build directory's grandparent), then the build directory.
- For a `.mbd`: the file, then the shared dump directory.
  The built-in files count as a directory that holds only them, so their value differs from that of a `midsDir` holding more files.
- For `check_slotting`: also the `Maths.mhd` it read, last.
- For `score`, `totals` and `set_bonus_lookup`: also `AttribMod.json` (and for `score` and `totals`, `Maths.mhd`), at the path given or the default.
- For `chain`: the files the planner reads for that call, as `ChainRun.ReadFiles` lists them, and no others.
  First `totals.json`, `enhanced_powers.json` and `powers_effects.json` from the directory the totals come from: the `<build>_clicksoff` dump when one sits beside the build, else the build directory.
  With a clicks-off dump the build directory's own files are not read, so they are not hashed.
  Then `archetypes.json` in the shared dump directory, the repository's `strategy/breakpoints.json`, and `AttribMod.json` in `midsDb` when given.
  Last, `data/canonical/manifest.json`, which stands for the canonical files.
- What the `chain` version does not cover: the planner reads one canonical power file per attack, the archetype file under `data/canonical/archetypes`, and others, out of more than 40,000.
  Hashing each one a call reads would mean tracking every read, and hashing the tree would read some 400 MB, so the folder is identified by its manifest instead.
  `data/canonical/manifest.json` records the SHA-256 of the source archive and the file count and size of each directory, and changes on every extraction.
  It is not checked against the files: a hand edit of a canonical file that leaves the manifest as it is does not change `data_version`.
  The root `manifest.json` is not read by the planner, so it is not part of the hash.
  The repository is found from the binary's directory and then the working directory.
  The order is fixed and each file counts by its name and content hash, not its path, so the value does not depend on the machine.
- `power_lookup` reads only the build directory.
- `rules` reads no data file, so its `data_version` is `unknown`.

A file's hash is cached by its full path, length and last-write time, and is computed again when either changes, so the value always describes the files as they are at that call.
An unchanged file is not read again; a change that keeps both the length and the last-write time is not seen.
`validate --format json` and `chain --format json` carry no `data_version`; the MCP results carry it.
The rules every tool follows are in [the MCP tool rules](../style-guides/mcp-server.md).

## Paths

Tools that take a build take `buildDir`: a Mids dump directory, as `validate` takes.
`check_legality`, `check_hard_limits` and `check_slotting` also take a `.mbd` file there, read through the same `MbdBuildSource` `validate` uses.
The other tools compute from power effects, which a `.mbd` does not hold, so they refuse a `.mbd` with `E180`.
`midsDir` is the shared dump directory.
When it is left out, the engine uses the build directory's grandparent, as `validate` does.
For a `.mbd` it uses the reference files built into the program instead, and never looks beside the file.
A build directory at or next to the filesystem root has nothing two levels above it, so `midsDir` is required there (`E164` naming `midsDir`).
The shared dump directory itself may be a filesystem root, such as the root of a mapped drive or a share.

`score`, `totals` and `set_bonus_lookup` also read `AttribMod.json`, and `score` and `totals` read `Maths.mhd`.
By default these sit in the parent of the shared dump directory, at `attribmod/AttribMod.json` and `Maths.mhd` (the `tests/fixtures` layout).
`attribModPath` and `mathsPath` override those two locations.
`check_slotting` reads `Maths.mhd` from that place too, and takes no path for it; with the built-in reference files it reads the built-in one.
When the shared dump directory is a filesystem root, those files have no default place.
Then `score` and `totals` need both paths, `set_bonus_lookup` needs `attribModPath`, and `check_slotting` needs a shared dump directory below the root; otherwise the tool refuses with `E164` naming `midsDir`.
`check_legality`, `check_hard_limits` and `chain` read nothing beside it.

A path that does not exist is rejected with `E164`, naming the parameter and the value as the client sent it.
The tools read only fixed file names inside `buildDir` and `midsDir`, plus the two files above.
No file name comes from the client.

A directory that exists but lacks a dump file is `E72`, naming the missing file by its fixed name, such as `expected file powers_effects.json`.
A dump file of the wrong shape is also `E72`.
A tool error carries no path the client did not send; see [Errors](#errors).
`E168` is a data-shape error: the shared `enums.json` has no name for an index in the totals.

## Tools

| Tool | Inputs | Result |
| --- | --- | --- |
| `rules` | none | `legality`, `hard_limits`, `enhancement_aspects` and `metrics`, each a list of `rule_id` and `summary`, in the order `coh-engine rules` prints them. |
| `check_legality` | `buildDir`, optional `midsDir` | `exit_code` and `diagnostics`: the enhancement legality rules' findings, in the JSON `validate --format json` prints. |
| `check_hard_limits` | `buildDir`, optional `midsDir` | The same shape for the hard-limit rules (slots, picks, pools, levels). The level 1 pick order (H-POWER-006) is checked when `buildDir` is a `.mbd` file; a dump directory has no `PowerSets`, so it is not checked there. |
| `check_slotting` | `buildDir`, optional `midsDir` | The same shape for the opt-in slotting rules (over-slotting past Enhancement Diversification, Luck of the Gambler, resistance and survivability uniques, late quality-of-life picks, rarer sets), as `validate --slotting` prints them. |
| `score` | `buildDir`, optional `midsDir`, `attribModPath`, `mathsPath` | `class_name` and `metrics`: each registered metric with a `number` or a `flag`. |
| `totals` | `buildDir`, optional `midsDir`, `attribModPath`, `mathsPath` | `totals` and `totals_capped`. Defense and resistance are percentages per damage type; mez, mez resistance, debuff resistance and elusivity are named by type; `scalars` holds the single-value totals. |
| `set_bonus_lookup` | `setName`, `buildDir`, optional `midsDir`, `attribModPath` | The set's `tiers` by piece count and its `special` per-piece bonuses. Each effect has its resolved `magnitude` and, where the game shows a percentage, `percent`. |
| `power_lookup` | `fullName`, `buildDir` | The power's record: `available_level` and `pick_level` as game levels (1-based), base recharge, cast time, endurance cost, `stat_include`, the effect types it carries, and `requires_powers` and `chosen`. |
| `chain` | `buildDir`, optional `midsDir`, `midsDb`, and an optional `options` object holding `stance`, `form`, `target`, `move` and `standoff` | `exit_code` and `stances`: the plans `coh-engine chain <buildDir> --format json` prints, one per stance. |

`check_legality` plus `check_hard_limits` give exactly the diagnostics `validate <build> --format json` prints, hard limits first.
Their `exit_code` follows the same rule as the CLI: 1 on any error, 2 on warnings only, otherwise 0.

`totals` and `score` run the same phases the parity tests run: assembly when the dump carries `power_assembly.json`, then slots, set bonuses and incarnates.
They need `totals.json` in the build directory for the class name.

`chain` plans through the same `ChainRun` the CLI command uses, so a plan is the one the CLI computes, with the same exit code rule (1 on an error finding, 2 on warnings only).
It calls the planner directly and never runs the command's text output.
The planning options sit in one object, `options`, which may be left out as a whole or member by member; each member left out keeps the CLI's default.
In it, `stance` is `melee`, `ranged`, `hybrid` or `all` (the default); `target` is `single` (the default) or `spawn:N`; `move` is `run` (the default), `jump` or `fly`; `standoff` is feet.
A call reads `{"buildDir": "...", "options": {"stance": "ranged", "target": "spawn:3"}}`.
`midsDb` names the directory holding `AttribMod.json`, which prices pets; a build that summons pets needs it, and without it is `E66`.
The CLI's `--assume` and `--clicksoff-dir` are not offered.
An option sent as `null` keeps its default, as one left out does.
A bad input is a tool error, and what it says depends on its kind:

- a `stance` or `move` outside its choices, such as `"stance": "side"`: `E231`, naming `options.stance`, the value and the choices;
- a value the engine refuses, such as `"standoff": 0`, or an unreadable input: that refusal's code, for example `E70` naming `options.standoff`;
- a `form` that is not one of the build's: `E65`, naming `options.form` and what it must be;
- a `midsDir` or `midsDb` that does not exist: `E164`, as for the other tools;
- a member of the wrong JSON type, such as `"standoff": "30"` or `"options": "ranged"`: `E231`, naming the member and the type its schema gives;
- a member `options` does not have, such as `"Stance"` or a misspelling: `E231`, naming it.

An argument a tool does not take is `E231` for every tool.
So a client still sending the old flat `stance`, `form`, `target`, `move` or `standoff` beside `buildDir` gets an error that says the name is a member of `options`, not the default plan.
`coh-engine ask` offers `chain` too, with `stance`, `form`, `target`, `move` and `standoff` as flat text arguments of its own; it passes them to the tool as its options.
`ask` checks the model's arguments against its own schemas as the server does, and its errors name the options by these flat names.

`set_bonus_lookup` matches `setName` against the set UID, ignoring case.
`buildDir` supplies the class that picks the modifier column.

## Tool descriptions

Each tool has one description, written once in `ToolDescriptions` (`src/CohEngine.Mcp/ToolDescriptions.cs`).
The MCP server publishes it, `coh-engine ask` offers it to the model, and this page repeats it below, one sentence a line.
`ToolDescriptionTests` fails when any of the three differs, when a description has fewer than three sentences, or when it does not say when not to use the tool.
`validate` is offered only by `ask`, for a `.mbd` build, in place of the tools that need a dump.

### `rules`

List the engine's rule registries: the legality rules, the hard-limit rules, the enhancement aspect handlers and the scoring metrics, each with its id and summary.
Use it to learn which checks and metrics exist and what an id in a finding means.
Do not use it to check a build: it reads no build, and its answer is the same for every build.

### `check_legality`

Check a build's enhancement legality: the placement, unique, mutually exclusive, lone set piece and duplicate set piece rules.
The findings come back as validate --format json prints them, with exit code 1 on an error, 2 on warnings only and otherwise 0.
Use it to ask whether the enhancements are allowed where they sit.
Do not use it for slot, pick, pool or level limits, which check_hard_limits checks, or for slotting advice, which check_slotting gives.

### `check_hard_limits`

Check a build against the game's hard limits: added slots, power picks, pools, levels and prerequisites.
The findings come back as validate --format json prints them, with the exit code rule of check_legality.
Use it to ask whether the game would accept the build at all.
Do not use it for enhancement legality, which check_legality checks, or for slotting advice, which check_slotting gives.

### `check_slotting`

Check how well a build is slotted: enhancements that Enhancement Diversification makes nearly worthless, and the slotting preferences.
The preferences cover Luck of the Gambler pieces, resistance and survivability uniques, late quality-of-life picks and rarer sets.
The findings come back as validate --slotting --format json prints them, without the legality and hard-limit findings.
Use it for advice on a legal build; do not use it to decide whether a build is legal, which check_legality and check_hard_limits answer.

### `score`

Compute a build dump's registered scoring metrics: the positional defense minimum, the minimum resistance, perma-Hasten and perma-Domination.
Each metric comes back as a number or a true-or-false flag, computed from the dump's power effects.
Use it to check a claim about one of these four metrics.
Do not use it for one total such as fire resistance, which totals gives, and do not give it a .mbd file, which holds no power effects.

### `totals`

Compute a build dump's base totals, uncapped and capped: defense and resistance per damage type as percentages, and the other totals.
The other totals are mez protection and resistance, debuff resistance, recovery, recharge, movement and the remaining single values.
Use it for any stated defense, resistance or other total of the build.
Do not use it for the four scoring metrics, which score gives, and do not give it a .mbd file, which holds no power effects.

### `set_bonus_lookup`

Look up an enhancement set's bonuses by the set's name (its UID), ignoring case.
Each magnitude comes back resolved for the build's class, with a percentage where the game shows one, so no scale arithmetic is needed.
Use it to learn what a set grants at each piece count.
Do not use it to learn which bonuses the build already has, which totals gives; a set it does not know comes back as an unknown result.

### `power_lookup`

Look up one power by its full name, such as Scrapper_Melee.Dark_Melee.Shadow_Punch, in a build dump's powers data.
It gives the game levels the power opens at and was taken at, its base recharge, cast time and endurance cost, its effect types and its prerequisites.
Use it for facts about one power of the build.
Do not use it for enhanced values, which totals gives, or to search by a display name; a name it does not know comes back as an unknown result.

### `chain`

Plan a build dump's attack chains: the rotation, its cycle time, damage per second and endurance cost, and the alternatives, one plan per stance.
The planning options stance, form, target, move and standoff keep the command line's defaults when left out.
Use it for questions about attack order, damage per second or endurance drain while attacking.
Do not use it for defense, resistance or other totals, which totals gives, and do not give it a .mbd file, which holds no power effects.

### `validate`

Validate the build file against the legality, hard-limit and format rules, as coh-engine validate does for a .mbd file.
The findings come back as validate --format json prints them.
Use it for every question about whether the build is legal.
Do not ask it for totals, metrics or chains: a .mbd file holds no power effects, so this is the only check on offer for it.

## Unknown results

A lookup that finds nothing answers with an explicit unknown, not an empty success and not a tool error.
The result has an `unknown` field holding the `E<NN>` message and omits the value:

```json
{"data_version":"sha256:...","unknown":"E167: no power named 'No.Such.Power' in ...; check the full name against the dump's powers_effects.json"}
```

`set_bonus_lookup` with a set the data does not hold gives `unknown` with `E166`, and `power_lookup` with a power the dump does not hold gives `unknown` with `E167`; `set` and `power` are absent.
A found result has no `unknown` field.

A known power can still leave a field unknown.
Older dumps lack the `RequiresPowers` and `Chosen` keys, and the loader fills them in as no prerequisites and chosen, which a real value of the same kind cannot be told from.
`power_lookup` reads the record itself, and when a key is absent it leaves that field out of `power` and names it in `unknown_fields`, for example `["requires_powers","chosen"]`.
A field the dump holds as empty (`"requires_powers": []`) is returned as that value, and a number that is genuinely 0 (an `activate_period` of a click power) is returned as 0.
Every other field of a power is required by the loader, so a dump without it is an `E72` error, never a silent 0.
No field of a set can be unknown: the set records have no optional field, and a `percent` that is absent means the game shows no percentage, not that the value is missing.
A caller must not fill the gap: no value was available.

## Errors

A tool failure that reaches the server's call-tool filter comes back as an MCP tool error (`isError: true`), never as a protocol error.
The SDK answers these itself, before the filter runs, with a JSON-RPC error:

- an unknown tool name: `-32602`;
- a `tools/call` whose parameters it cannot read: `-32603`, for `arguments` given as a string or an array, for a call with no tool name,
  and for an escaped lone surrogate such as `"\udc00"` in a value or an argument's name;
- JSON nested deeper than its parser takes, about 64 levels: `-32700`;
- a call the client cancelled, which the SDK does not answer.

A tool error's text is `E<NN>: <summary>; argument "<name>" is "<value>"; expected [file ]<file or value>; <fix>`, with the parts that do not apply left out, for example:

```text
E180: the tool computes from a Mids dump and was given a .mbd file, which holds no power effects; argument "buildDir" is "x.mbd"; give the build's Mids dump directory as buildDir, ...
```

The summary and the fix are fixed text from `ErrorCodeTable`, which holds a row for each code a tool can raise.
Where a row has a fix for the argument that failed, such as `buildDir` for `E164`, that fix is sent.
The argument's name and value are the client's own, each written as a JSON string literal.
Each is cut at 200 characters before it is encoded, with a note of the full length; the value is read whole first, as the SDK already holds it.
`JavaScriptEncoder.Default` then writes every code unit outside a valid surrogate pair as `\uFFFD`.
It escapes every character outside printable ASCII and the characters `"`, `\`, `'`, `+`, `<`, `>`, `&` and the backtick: `a'` arrives as `"a\u0027"`.
The `unknown` text of a lookup that finds nothing echoes the name the same way.
So a value such as `a'; expected file totals.json; give nothing` stays inside its quotes and cannot pass for the server's own clauses.
A value that is not a JSON string is echoed as the text of its JSON.
An expected file is one of the fixed names the engine reads, and an expected value one of a fixed list.
The engine's own message, with its paths, is never sent; the matching `coh-engine` command prints it.
A failure with no code of its own is `E232`.

Tool arguments use camelCase names; result fields use snake_case.

## `validate --expect`

```text
coh-engine validate <build_dir> --expect defense.ranged=34.96
```

`--expect` is repeatable.
After the normal run, the engine computes the build and compares each claim with its number.
A claim names a registered scoring metric, or a total as `defense.<type>` or `resistance.<type>`.
`<type>` is a damage type or position (`Melee`, `Ranged`, `AoE`, `Smashing`, `Fire` and the rest), in any case.
A total is the uncapped percentage, the same number the `totals` tool gives in `defense_percent` and `resistance_percent`.
A numeric claim matches when the number, rounded once, half away from zero, to the claim's own number of decimal places, equals the claim.
A total is rounded from its unrounded value, with no intermediate rounding, the same way the four metric names have always been compared.
A total of `12.34499` matches the claim `12.34` and not `12.35`; a total of `12.3451` matches `12.35`; and `12.3` matches the first, because a claim of one decimal place rounds it to 12.3.
A flag metric (`perma_hasten`, `perma_dom`) takes `true` or `false`.

Each claim that does not match adds one error diagnostic to the run's output, and the command exits 1.
The diagnostic has rule `P-EXPECT-001` and message code `E160`.
It uses the text format and the `--format json` fields `validate` already uses.
The `expected` and `actual` fields carry both values.
The text form reads like this, where the message ends with a fix:

```text
build:1:1: error: P-EXPECT-001: E160: defense.ranged is 34.959024..., expected 40.1; correct the claim, ...
```

The metric names are the ones `coh-engine rules` lists under scoring metrics (`defense_positional_min`, `resist_min`, `perma_hasten`, `perma_dom`); they stay as they were, so no earlier claim breaks.
The dotted names are added beside them.
`--expect` needs a Mids dump directory; a `.mbd` file is `E163`, because a `.mbd` holds no power effects to compute totals from.

The regression test for a ranged-defense claim runs against the committed reference build `shield_scrapper_set_bonuses`, whose Mids dump holds a ranged defense of 34.959024 percent.
`defense.ranged=34.96` holds and `defense.ranged=40.1` fails with that actual value.

## Error codes

| Code | Meaning |
| --- | --- |
| `E160` | An `--expect` claim does not match the computed number. |
| `E161` | An `--expect` names neither a registered metric nor a `defense.<type>` or `resistance.<type>` total. Input error, exit 1. |
| `E162` | An `--expect` value does not fit the number it names (not a number, or not `true` or `false` for a flag). Input error, exit 1. |
| `E163` | `--expect` was given a `.mbd` file. Input error, exit 1. |
| `E164` | A build, shared dump directory or other path given to an MCP tool or to a command (`validate`, `score`, `chain`, `ask`) does not exist; the message names the argument and the path. |
| `E166` | `set_bonus_lookup` found no set with that name; the result's `unknown` field carries it. |
| `E167` | `power_lookup` found no power with that full name in the dump; the result's `unknown` field carries it. |
| `E168` | The shared `enums.json` does not cover an index in the build's totals. |
| `E180` | A tool, or the CLI `score` or `chain` command, that computes from power effects was given a `.mbd` file, in any letter case. Tool error, or exit 1. |
| `E230` | A command line the command does not take; the line says what is wrong and how to correct it. Usage error, exit 2. |
| `E231` | A tool argument is missing, is not one the tool takes, or is not a type or value the tool takes, such as a `chain` stance outside `melee`, `ranged`, `hybrid` and `all`. Tool error. |
| `E232` | A tool failed for a reason the server does not describe to the client. Tool error. |

`E165` (the `chain` tool was not available) is retired: the tool works.

A claim that is not of the form `name=value` is a usage error (exit 2), like any other bad argument.
