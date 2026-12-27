# C# style guide

The build enforces most of this guide: every warning is an error, so a rule set to warning fails `dotnet build` on your machine before it reaches CI.
Each rule below names the rule id or check that enforces it, or says "review only" when nothing checks it.

## What enforces the rules

| Layer | Where it is set | What it checks |
| --- | --- | --- |
| Compiler and .NET analyzers (`CS`, `CA`, `IDE`) | `Directory.Build.props`: `TreatWarningsAsErrors`, `AnalysisMode` `AllEnabledByDefault`, `AnalysisLevel` `latest-recommended`, `EnforceCodeStyleInBuild` | Nullable flow, API use, the code-style options set to `warning` in `.editorconfig` |
| StyleCop.Analyzers (`SA`) | `Directory.Build.props`, `stylecop.json` | Layout, ordering and naming |
| Meziantou.Analyzer (`MA`) | `Directory.Build.props` | Correctness and API use, method length (`MA0051`) |
| SonarAnalyzer.CSharp (`S`) | `Directory.Build.props`; severities in the root `.editorconfig` | The 348 rules active in the SonarQube Cloud profile "Sonar way comprehensive", as warnings |
| `PS0001` | `src/CohEngine.Analyzers`, loaded into every other project by `Directory.Build.props` | Identifier length |
| Trim and AOT analyzers (`IL2xxx`, `IL3xxx`) | `IsAotCompatible` in the Core, Ai and Mcp projects; `PublishAot` in the Cli project | Reflection and run-time code generation that native AOT cannot compile |
| `dotnet format --verify-no-changes --severity error` | The `pre-commit` hook and the `build` workflow | Formatting and every `error`-severity style rule |
| CodeQL `security-and-quality` | `.github/workflows/codeql.yml`; the ruleset gates on every alert | The patterns in [Patterns code scanning rejects](#patterns-code-scanning-rejects) |
| SonarQube Cloud | `.github/workflows/sonar.yml`, [the Sonar page](../ci/sonar.md) | The same rules on the server, the quality gate, and the rule gate |

Severities live in two `.editorconfig` files: the root file and one in `tests/`.
`AnalyzerProjectTests` holds the Sonar list in the root file to 348 warnings and fails when a nested file changes a Sonar rule.

## Conventions

- Nullable reference types are on in every project (`Nullable` in `Directory.Build.props`); a nullable warning (`CS86xx`) is a build error.
  Turning them off in a file with `#nullable disable`: review only.
- `using` directives sit outside the namespace: `SA1200`, with `usingDirectivesPlacement` set to `outsideNamespace` in `stylecop.json`.
- Namespaces are file-scoped.
  `csharp_style_namespace_declarations = file_scoped` is set at `suggestion` severity, which neither the build nor `dotnet format --severity error` reports: review only.
- Explicit types, not `var`: the `csharp_style_var_*` options are `false:silent`, so nothing reports `var`: review only.
- Explicit constructors, not primary constructors: `IDE0290` is off for that reason; review only.
- A field that is assigned only in the constructor is `readonly`: `IDE0044` (`dotnet_style_readonly_field = true:warning`).
- A local function that captures nothing is `static`: `IDE0062` (`csharp_prefer_static_local_function = true:warning`).
- A namespace matches its folder: `IDE0130`, raised to warning for `src/` and `tests/`.
- No `this.` qualification: `SA1101` is off and the `dotnet_style_qualification_*` options are `false`; review only.

## Naming

- Types, methods, properties, events and public fields are PascalCase.
  The `.editorconfig` naming rules set this at `suggestion` severity; `SA1300` reports an element that starts lower-case.
- Private fields are camelCase with no prefix, for example `private readonly HttpClient http;`.
  `SA1306` reports a field that starts upper-case, and `SA1308` refuses the `m_` and `s_` prefixes.
- Static readonly fields start upper-case: `SA1311`.
- Test methods use `Snake_case` names that read as statements; `CA1707` is off under `tests/` to allow the underscores.

### Identifiers are at least three characters

These names have at least three characters: locals, parameters (lambda parameters included), `foreach` and `for` variables, and `catch` declarations.
So do `out var` and pattern designations, and fields, constants and event fields included.
The length is measured after leading underscores, so `_id` fails and `_` passes.
Types, methods and properties are out of scope.

The allowed short names are `_`, `xp`, `inf`, `i`, `j` and `k`, with or without a leading underscore.
`xp` and `inf` are the game's own words and already appear in names such as `xpRate`.
`ex` is not allowed, so a caught exception is named `exception`.

Enforcement: `PS0001`, the `ShortIdentifierAnalyzer` in `src/CohEngine.Analyzers`, tested by `ShortIdentifierAnalyzerTests`.
No StyleCop, Meziantou, Sonar or `.editorconfig` naming rule can express a length, so the rule is code.
Changing the allowed list is a change to the analyzer, its tests and its `AnalyzerReleases` files.

## Native AOT safety

The CLI publishes as a native AOT binary for `win-x64`, the one published runtime.
`linux-x64` is listed in `RuntimeIdentifiers` only so that a restore on Linux writes the same lock file.

- No reflection over types the trimmer cannot see, no `dynamic`, and no run-time code generation in `CohEngine.Core`, `CohEngine.Ai` or `CohEngine.Mcp`.
  `IsAotCompatible` turns on the trim and AOT analyzers, and the build fails on what they report.
  For example, `Type.GetMethods()` on an unknown type is `IL2075`, and reflection-based `JsonSerializer.Serialize` is `IL2026` and `IL3050`.
- JSON is read and written through source-generated `JsonSerializerContext` classes, one per area, in files named `*JsonContext.cs`.
  Reflection-based serialization fails the build through `IL2026` and `IL3050`.
  `[ExcludeFromCodeCoverage]` is allowed only on those context files: `scripts/dev/check-coverage-exclusions.cs`, in the `pre-commit` hook and the `build` workflow.
- The MCP server registers its tools by type, with source-generated JSON metadata, and never scans assemblies.
  Review only; the trim analyzers report a scan that reflects over unknown types.
- The published binary runs: the `binary` job publishes the CLI with `-r win-x64` and runs the result alone, from an empty folder.
  The steps are in `.github/actions/package`.
  The in-process tests cannot see a trimming failure, so this job is the check for one.

## Patterns code scanning rejects

CodeQL runs `security-and-quality` on every pull request, and the ruleset blocks a pull request that adds an alert.
These patterns produced most of the alerts. Write the second form.

### Casts to a value's own type

Rule: `cs/useless-cast-to-self`.
Delete the cast. When a collection expression needs a target type, give the generic arguments instead of casting.

```csharp
// before
.Select(group => (IReadOnlyList<string>)[.. group.Where(keep)])
// after
.Select<IReadOnlyList<string>, IReadOnlyList<string>>(group => [.. group.Where(keep)])
```

### Joining paths

Rule: `cs/path-combine`.
Use `Path.Join`. `Path.Combine` silently drops everything before a rooted second argument.
No build analyzer reports `Path.Combine`; CodeQL is the only check.

```csharp
// before
Path.Combine(Store.MidsDirectory, "enhancements.json")
// after
Path.Join(Store.MidsDirectory, "enhancements.json")
```

### Float comparison

Rules: `cs/equality-on-floats`, Sonar `S1244`.
Never write `==` or `!=` on a float or double. Write the comparison the code means:

- A quantity that cannot be negative is tested with `> 0` or `<= 0`, once its source shows it cannot be negative.
- A value on the float32 grid, one `F32.Round` produced or a sum of such values, is tested with `F32.IsZero`.
  Every such value is a whole multiple of 2^-149, so half that separates zero from all of them and the test is exact.
- Where the representation is the question, such as a shortest round-trip spelling, compare bit patterns with `BitConverter.DoubleToInt64Bits`.
- Exact IEEE-754 equality, only where that is the meaning, goes through `Exact.Same` in `src/CohEngine.Core/Maths/Exact.cs`.
  NaN equals nothing, not even NaN, and 0.0 equals -0.0.

```csharp
// before
if (accumulator != 0)
// after
if (!F32.IsZero(accumulator))
```

The callers of `Exact.Same` are the ones whose meaning is exact equality on arbitrary doubles:
the division guard and the `and_`/`or_` truth test in `Expressions/Evaluator.cs`, the profile `==` operator in `Registry/ScoringMetrics/Scoring.cs`,
the summation compensation and the zero case of `General` in `Chain/PyFloat.cs`, and the zero case of `NumberRepr` in `Diagnostics/PyText.cs`.

### Filtering inside a loop

Rules: `cs/linq/missed-where`, `cs/linq/missed-select`.
Put the condition in `Where` and the projection in `Select`, and keep the loop body for the work.
Evaluation order does not change, because `Where` is lazy.

```csharp
// before
foreach (SubPower sub in buildPower.SubPowers) { if (sub.StatInclude) { ... } }
// after
foreach (SubPower sub in buildPower.SubPowers.Where(sub => sub.StatInclude)) { ... }
```

### Disposal

Rule: `cs/local-not-disposed`.
Declare every `IDisposable` local (readers, streams, `JsonDocument`, `HttpClient`, messages, `CancellationTokenSource`) with `using`, so a throw cannot skip the dispose.

```csharp
using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
```

### Other patterns

- Useless assignment to a local (`cs/useless-assignment-to-local`): delete it.
- Empty block or loop body (`cs/empty-block`): remove it, or write the statement it stands for.
- String concatenation in a loop (`cs/string-concatenation-in-loop`): use `string.Join` or `StringBuilder`.
- Nested `if` that can be one (`cs/nested-if-statements`): combine them outside literal-port arithmetic.

### Generated code

Findings under `obj/` (JSON source-generator output, the xUnit entry point) are not ours to edit.
CodeQL ignores `paths-ignore` for a language analysed with a build, so `scripts/ci/filter-sarif.cs` removes results whose path has an `obj` segment from the C# results before upload.

## Suppressions

Nothing is suppressed. A finding is fixed in code.
Every way of hiding a finding counts as a suppression:

- `#pragma warning disable`, `[SuppressMessage]` or `[UnconditionalSuppressMessage]` in `src/` or `tests/`; no analyzer reports one: review only.
- A rule switched off for a folder or a file in an `.editorconfig`, or its severity lowered there.
- A code-scanning alert dismissed on the Security tab.
- A Sonar issue ignored or accepted on the server.

Two enforced rules can conflict at one site, such as a conditional-expression rule and the no-nested-ternary rule `S3358`.
The code is then restructured, by extracting a method or writing a switch expression, until both pass.
Neither rule is dropped or weakened.

### The one exception

Exact floating-point equality in `src/CohEngine.Core/Maths/Exact.cs`.
`Exact.Same` compares two doubles with IEEE-754 equality, as the Mids arithmetic does: NaN equals nothing, not even NaN, and 0.0 equals -0.0.
The engine's results must match the Mids reference dumps, so the callers listed under [Float comparison](#float-comparison) need that exact test, and no tolerance can replace it.
`ExactTests.Same_matches_pythons_equality` in `tests/CohEngine.Core.Tests/Maths/ExactTests.cs` pins its result for equal values, neighbouring values, both zeros, NaN and the infinities.

The exception is carried in three places, for the same line:

- `S1244`: `dotnet_diagnostic.S1244.severity = none` under `[src/CohEngine.Core/Maths/Exact.cs]` in the root `.editorconfig`.
- The same rule on the server: the `sonar.issue.ignore.multicriteria` entry `e1` in `.github/workflows/sonar.yml`; [the Sonar page](../ci/sonar.md) lists it.
- `cs/equality-on-floats`: code-scanning alert 356, dismissed.

`AnalyzerProjectTests` fails when any other Sonar entry appears outside the profile list, or when a nested `.editorconfig` changes a Sonar rule.

### Configuration still to be removed

These entries switch rules off and are not yet removed; each is later work, and no entry is added to them.

| Rule | Scope | Reason recorded in the file |
| --- | --- | --- |
| `SA1633`, `SA0001`, `SA1600` | All C# | File headers and XML documentation are off before v1.0, to be re-evaluated then |
| `SA1309`, `SA1101`, `IDE0290`, `IDE0046` | All C# | House conventions: no `this.`, explicit constructors, and no ternary that would nest |
| `CA1707` | `tests/` | `Snake_case` test names; removing it means renaming the test methods |
| The 19 `dotnet_naming_rule.*.severity = suggestion` lines (`IDE1006`) | All C# | Not recorded. At `suggestion` the build does not report them. Two contradict the house rule of camelCase private fields with no prefix: `s_camelCase`, which `SA1308` refuses, and `_camelCase`, which `SA1309` reports but which is off at the root. So removing them means deleting those two and raising the rest to `warning` |
| Sonar rules outside the profile | All C# | Set to `none`, so the local build runs exactly the server's profile |

The `S9999-*` entries in the Sonar block are not on this list.
They are SonarAnalyzer's utility analyzers, which write data files for the SonarQube scanner: log, file metadata, metrics, symbol references, telemetry, test-method declarations and token types.
`S9999-warning` writes the scanner's analysis-warnings file when the Roslyn version is older than Sonar supports.
None of them reports a diagnostic, so switching them off hides no finding.
