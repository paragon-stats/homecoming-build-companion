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

Severities live in `.editorconfig` files: the root file, one in `tests/`, and six under `src/CohEngine.Core/`.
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
- The published binary runs: the `binary` job publishes the CLI with `-r win-x64` and runs `--version` and `--help` on the result.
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

A finding is fixed in code.
The repository holds exactly one suppression of a finding, and no other is added.

- `S1244` on `src/CohEngine.Core/Maths/Exact.cs`: the one exact float comparison, `Exact.Same`, whose callers are listed under [Float comparison](#float-comparison).
  The local build carries it as `dotnet_diagnostic.S1244.severity = none` under `[src/CohEngine.Core/Maths/Exact.cs]` in the root `.editorconfig`.
  The server carries it as the `sonar.issue.ignore.multicriteria` entry `e1` in `.github/workflows/sonar.yml`; [the Sonar page](../ci/sonar.md) lists it.
  `AnalyzerProjectTests` fails when any other Sonar entry appears outside the profile list, or when a nested `.editorconfig` changes a Sonar rule.
- In source: no `#pragma warning disable`, `[SuppressMessage]` or `[UnconditionalSuppressMessage]` in `src/` or `tests/`.
  No analyzer reports one: review only.

### Rule configuration

These entries turn a rule off for a reason recorded beside it, for all code or for a folder.
They are configuration, not suppressions of a finding, and a new one needs its reason written beside it: review only.

| Rule | Scope | Reason recorded in the file |
| --- | --- | --- |
| `SA1633`, `SA0001`, `SA1600` | All C# | File headers and XML documentation are off before v1.0, to be re-evaluated then |
| `SA1309`, `SA1101`, `IDE0290`, `IDE0046` | All C# | House conventions: no `this.`, explicit constructors, and no ternary that would nest |
| `MA0051` | `src/CohEngine.Core/` `Chain`, `Damage`, `Names`, `Pets`, `Statistics` | Method length, for ported functions kept at their original length |
| `IDE0010`, `IDE0045`, `IDE0046`, `IDE0066`, `IDE0072`, `IDE0075`, `IDE0078`, `IDE0083`, `MA0051` | `src/CohEngine.Core/Totals/`, `Enhancement/AspectRouting*.cs` | Branch and switch rewrites, for arithmetic kept in its ported order |
| `CA1707`, `SA1202` | `tests/` | `Snake_case` test names; helper order in test classes |
| Sonar rules outside the profile | All C# | Set to `none`, so the local build runs exactly the server's profile |

### Dismissed CodeQL alerts

CodeQL has no file-level exclusion here; an alert that cannot be fixed without changing ported behaviour is dismissed on the Security tab with a written reason.
Six are dismissed as "won't fix". A new dismissal needs its reason recorded on the alert: review only.

| Alert | Rule | Location | Reason |
| --- | --- | --- | --- |
| 356 | `cs/equality-on-floats` | `src/CohEngine.Core/Maths/Exact.cs:16` | The one exact float comparison, the same line as the `S1244` entry |
| 188 | `cs/complex-condition` | `src/CohEngine.Core/Assembly/CrossPowerPass.cs:169` | The condition keeps the ported branch order |
| 216 | `cs/linq/missed-where` | `src/CohEngine.Core/Totals/ActorTotalsCalculator.cs:101` | The loop calls `Mag` for every Fly effect, and `Mag` can throw for an unported expression; `Any` would stop at the first match and change which effects are evaluated |
| 189 | `cs/complex-condition` | `src/CohEngine.Core/Enhancement/SlotValue.cs:84` | The long condition keeps the ported branch order |
| 190, 191 | `cs/simplifiable-boolean-expression` | `src/CohEngine.Core/Enhancement/SlotValue.cs:84-85` | `!(mag <= 0.0)` and `!(mag >= 0.0)` are true for NaN, which `mag > 0.0` and `mag < 0.0` are not |
