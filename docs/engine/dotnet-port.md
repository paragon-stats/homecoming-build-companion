# .NET port of the build engine

The C# engine in `CohEngine.slnx` is a port of the Python engine that lived in `src/coh_engine/` until #108 removed it.
It is checked against the same Mids reference dumps, value for value.
This page covers its layout, the single-precision contract, how fixtures are found, how a parity test is written, and which error codes each stage owns.

## Layout

| Path | Holds |
| --- | --- |
| `src/CohEngine.Core/Maths/` | `F32` (single-precision quantization) and `MathTables` (the Maths.mhd tables). |
| `src/CohEngine.Core/Data/` | One record per Python dataclass, one source-generated `JsonSerializerContext` per dump family, the family loaders (`EffectData`, `EnhancementData`, `AssemblyData`, `ArchetypeData`, `LevelData`, `SetBonusData`, `TotalsData`, `IncarnateData`). |
| `src/CohEngine.Core/Registry/` | `RuleRegistry`: the legality, hard-limit, enhancement-aspect and metric registries as explicit lists. |
| `src/CohEngine.Core/Expressions/`, `Assembly/`, `Enhancement/`, `SetBonuses/`, `Totals/` | The numeric core; see [Numeric core](#numeric-core). |
| `src/CohEngine.Core/CliRunner.cs` | The whole CLI. `src/CohEngine.Cli/Program.cs` is a one-line shim. |
| `tests/CohEngine.TestSupport/` | `FixtureStore` and `BuildFixture`. They are test-only, so they never ship in the CLI. |
| `tests/CohEngine.Core.Tests/` | `Maths/`, `Data/` (`[Trait("Category", "Fixtures")]`) and `Parity/` (`[Trait("Category", "Parity")]`). |
| `tests/CohEngine.Cli.Tests/` | CLI tests, including the capture comparisons in `CliParityTests`. |
| `tests/fixtures/` | The Mids reference dumps (`mids/`), `attribmod/AttribMod.json`, `Maths.mhd`, and the CLI and MCP captures (`cli/`, `mcp/`). The C# suites read them, as the Python suites did. `Maths.mhd` and the files of `mids/` that `BuildPaths.MbdSharedFiles` lists are also built into the program. |

Records keep the Python field names in PascalCase (`n_magnitude` becomes `NMagnitude`) and the Python types.
They are immutable, because the test fixture store shares them across tests.
A field older dumps lack takes its Python default from a `[JsonConstructor]` parameter default, since the source generator writes `default(T)` into an absent init-only property.
A Python `frozenset` is an `IReadOnlySet<T>`, filled from an internal `ISet<T>` that the JSON binds to.
A repeated key keeps the last record, as a Python dict comprehension does.
Expression strings stay strings until they are parsed in P2.
Serialization uses source generation only. Reflection-based `JsonSerializer` calls are not allowed, because the CLI publishes Native AOT.

## The F32 contract

Mids stores its numbers as C# `float`.
The Python port mirrors that with `maths.f32`, which rounds a double to the nearest single, ties to even, and keeps it as a double.
`F32.Round(double)` gives the same result for every input, including `-0.0`, NaN and the infinities.
It throws `OverflowException` for a finite value that would round past the single range, because Python's `struct.pack("f")` refuses that value too.

On load, a field gets `[JsonConverter(typeof(F32JsonConverter))]` exactly when the Python loader wraps it in `f32()`.
A list the Python quantizes cell by cell, such as the totals vectors, gets `F32ListJsonConverter`.
A field the Python loader reads raw, such as the archetype caps or the `enhanced_powers.json` values, stays a plain `double`.
P2 code quantizes at the same points the Python does, and the Python code, in the history before #108, is the reference for where those points are.

## Finding fixtures

`FixtureStore.Locate(AppContext.BaseDirectory)` walks up from the test assembly to the directory that holds `CohEngine.slnx`, and roots the store at `tests/fixtures`.
Shared database dumps load lazily as properties (`Archetypes`, `EnhancementEffects`, `SetBonuses`, `Levels`, `Maths`, and the rest), and each file is read once.
`Build(name)` returns a `BuildFixture` for `tests/fixtures/mids/builds/<name>/` with one lazy property per file.
`BuildNames()` lists the build directories in ordinal order, so a theory over builds picks up a new dump without a code change.
The test projects share one store through `Fixtures.Store` in `tests/CohEngine.Core.Tests/Fixtures.cs`.

## Writing a parity test

A parity class follows `tests/CohEngine.Core.Tests/Parity/ParityScaffoldTests.cs`:

1. Mark the class `[Trait("Category", "Parity")]`.
2. Make each test a `[Theory]` with `[MemberData(nameof(Builds))]`, where `Builds => Fixtures.Builds()`.
3. Load the expected side from the build's dump through `Fixtures.Store.Build(name)`.
4. Compute the actual side with the engine.
5. Compare every field with `ParityAssert.Equal(expected, actual, path)`, where `path` names the build and the field, for example `"{name}.Totals.Def"`.

`ParityAssert` quantizes only the dumped side with `F32.Round` and compares it to the actual value with `==`, the `f32(want) == got` idiom of the Python suite's `test_base_totals_parity.py`.
Engine output must therefore already be single precision, and a missing final quantization fails the test.
`0.0` equals `-0.0`, and NaN equals nothing.
A failure reports the field path and both values, as does a count mismatch (`ParityAssert.Count`) and a dumped value past the single range.
The scaffold compares engine output on every build.
A field the Python engine also misses is listed in its `KnownGaps` with the Python engine's value, and the C# must equal that value while still differing from Mids.
Effect magnitudes are compared against the Python engine's per-build mismatch count, effect count and a SHA-256 digest of the magnitude sequence,
since the engine reads the pre-Pass5 magnitude and differs from `Math_Mag` on most builds.
The per-power values neither engine computes (accuracy, range, damage, effect durations) keep the dumped value through its `StandIn` helper.

## The literal-port boundary

Totals/ and Enhancement/AspectRouting are literal ports of MidsReborn, with no "simplify" refactors.
Ported code carries no comments that cite the MidsReborn source; the parity tests prove fidelity.
Everything else follows the registry pattern in `docs/style-guides/engine-architecture.md`.
A new rule is a new entry in an explicit list, and nothing is discovered by reflection.

## Numeric core

The numeric core is laid out on the phases of Mids 4.0's `PlannerPowerPipeline` and `ActorTotalsCalculator`.
Its arithmetic is the Python's, which is Mids 3.x, because the 3.x reference dumps are the only goldens.

| Python | C# | Mids 4.0 phase |
| --- | --- | --- |
| `expressions.py` | `Expressions/Evaluator`, `Parser`, `Conditionals`, `ExpressionContext` | `Expressions.Parse`, `Effect.ValidateConditional`, `Effect.CanInclude` |
| `assembly.py` per power | `Assembly/PowerAssembler`, `PetAbsorption`, `Absorption`, `Chance` | `ExecuteAssemblyPhase`, `GBPA_SubPass0_AssemblePowerEntry` |
| `assembly.py` cross-power | `Assembly/CrossPowerPass` | `GBPA_ApplyCanonicalCrossPowerGlobalBoostEffects` |
| `enhancement.py`, `ed.py`, `enh_pipeline.py` | `Enhancement/SlotValue`, `Ed`, `Pipeline` | `GBPA_Pass1_EnhancePreED`, `GBPA_Pass2_ApplyED` |
| `pass3.py`, `enh_aspects.py` | `Enhancement/AspectRouting`, `GlobalEnhance` | `GBPA_Pass3_EnhancePostED`, `GBPA_Pass4_Add` |
| `set_bonuses.py` | `SetBonuses/Accumulator`, `RuleOfFive`, `ExemplarGate`, `SetSlotting` | `Build.GenerateSetBonusData` |
| `incarnate.py` | `Totals/Incarnate/IncarnateResolver` | `GBPA_ApplyIncarnateEnhancements` |
| `effect.effect_mag` | `Totals/EffectMagnitude` | `Effect.Mag`, `DatabaseAPI.GetModifier` |
| `base_totals._apply_enhance_effects` | `Totals/Phases/EnhancementBucketPhase` | `ExecuteEnhancementBucketPhase` |
| `base_totals._compute_enh_multipliers` | `Totals/Phases/PerPowerEnhancementMathPhase` | `ExecutePerPowerEnhancementMathPhase` |
| `base_totals._apply_buff_effects` | `Totals/Phases/SelfBuffBucketPhase` | `ExecuteSelfBuffBucketPhase` |
| `base_totals._gbd_*` | `Totals/ActorTotalsCalculator` | `ActorTotalsCalculator.Calculate` |
| `base_totals.compute_base_totals` | `Totals/Pipeline.ComputeBaseTotals` | `Toon.GenerateBuffedPowerArray` |
| `statistics.compute_power_stats` | `Totals/PowerStatistics` | per-power buffed scalars |

The quantization rule: every place the Python calls `f32(...)`, the C# calls `F32.Round(...)`, and nowhere else.
Accumulations keep the Python's order, so a sum is a loop, never a LINQ `Sum`, which may vectorize and reorder.
Every analyzer rule applies here as to the rest of the code.
Where a rule's rewrite would move an operation or a narrowing point, the code is restructured instead, and the parity tests hold the results.

One divergence is ported as it stands.
An effect carrying `ActiveConditionals` counts only when its conditions hold, and an effect with a `SpecialCase` never counts, because the `CanInclude` character-state switch is unported.
Mids keeps many default-true special cases, so a build where one feeds a read bucket under-reports until #31 lands.
`BaseTotalsParityTests.Excluded_conditionals_do_not_affect_totals` forces every such effect back in through
`Pipeline.BuildOptions.IncludeAllConditionals` and checks the committed builds' totals do not move.

## Rule layer and CLI

The rule layer follows `docs/style-guides/engine-architecture.md`: the context is built once, a rule is a pure function of it, and the runner folds the registered rules.
A Python decorator becomes one line in an explicit list in `Registry/RuleRegistry.cs`, in the order the Python registered them.
Nothing is found by reflection.

| Python | C# registration | Rule body |
| --- | --- | --- |
| `@legality_rule` in `legality.py` | `RuleRegistry.LegalityRules`, run by `LegalityRunner` | `Registry/LegalityRules/*Rule.cs` |
| `@hard_limit_rule` in `hard_limits.py` | `RuleRegistry.HardLimitRules`, run by `HardLimitRunner` | `Registry/HardLimitRules/*Rule.cs` |
| `@metric` in `scoring.py` | `RuleRegistry.ScoringMetrics`, resolved by `Scoring.MetricValueOf` | `Registry/ScoringMetrics/*Metric.cs` |
| `@_register` in `enh_aspects.py` | `RuleRegistry.EnhancementAspects` (identities only; the handlers are `Enhancement/AspectRouting`) | `Enhancement/` |
| `diagnostics.py` | `Diagnostics/Diagnostic`, `DiagnosticFormatter` | |
| `profiles.py`, `at_names.py` | `Profiles/ProfileResolver`, `AtNames` | |
| `exemplar.py` | `Exemplar/ExemplarWindow` | |
| `__main__.py` `rules`, `validate` | `CliRunner`, `ValidateArguments`, `Registry/ValidateCommand` | |

`rules` lists the registries from `RuleInfo`, so the listing and the rule bodies cannot drift.
`validate` takes a Mids dump directory.
A `.mbd` file goes through `IMbdBuildSource`, which the build-file reader implements; with no source `validate` reports the form as unavailable (E72).
`scoring.score_build` takes the attack chain's endurance per second as an argument, because the chain planner is a separate port.

Messages, fixes and the expected and actual values are the Python strings.
`Diagnostics/PyText` prints Python's `repr`, `str` and float repr, and `DiagnosticFormatter` writes the JSON by hand to match `json.dumps(indent=2)`: ASCII only, lowercase `\u` escapes.
The stock JSON writer escapes `'` and `+` and writes non-ASCII differently, so it cannot reach byte equality.

The CLI parity method: `tests/fixtures/cli/` holds the Python engine's stdout and exit code for `rules` and for `validate` in both formats over every build under `tests/fixtures/mids/builds/`.
`CliParityTests` runs the same commands in process and compares the text exactly.
The folder's README gives the capture commands.
A new sample build needs a new capture, and `Every_sample_build_has_a_capture` fails until it has one.

## Error codes

Existing codes keep their numbers.
The loaders reuse the Python messages.
`E85` is a record or effect missing a key in `assembly_powers.json`, `assembled_powers.json` or `power_assembly.json`, or a `slots.json` entry without `ProcInclude`.
`E86` is a build power with no record.
Loaders throw typed exceptions (`InvalidDataException`, `FileNotFoundException`, `JsonException`).
`Diagnostics/ErrorCodes.cs` lists every code the Python uses, and `EngineException` carries a message that already starts with its code.
The CLI prints such a message as `error: <message>` on stderr and exits 1; a missing file, or a dump of the wrong shape, is E72.
A build, shared dump directory or other path the user names that does not exist is E164; a `.mbd` given where a dump directory is needed is E180.
Every command and tool checks both through `Registry/BuildPaths` before it reads a file, and the message names the argument and the path given.

| Block | Owner |
| --- | --- |
| E100-E109 | P3b |
| E110-E119 | P3c |
| E120 and up | CP work |
| E190-E199 | `extract-canonical` |
| E200-E209 | `patch-notes` |
| E210-E219 | `source-manifest` |
| E220-E229 | `patch-notes` |
| E230-E239 | command lines and tool arguments: E230 a bad command line (exit 2), E231 a bad tool argument |

`patch-notes` and `source-manifest` are ports of the Python `scripts/forum_scrape/patch_notes.py` and `manifest.py`.
The Python numbers for the same errors (E01 to E05, E24, E60 to E68) are taken by engine codes, so the ports number them anew.

## Chain planner

The `chain` command plans a build's attack rotation and layers the damage of auras, patches, pets, click buffs and debuffs over it.
The C# port prints byte-identical text and JSON to the Python on every sample build, apart from the rotation's range figure (#315), which only the C# port prints.
`tests/fixtures/cli/chain/README.md` says how the captures were made.

| Python | C# | Holds |
| --- | --- | --- |
| `damage_model.py` | `Damage/DamageModel` and one file per record and enum | `DamageModel` holds the source names and `Evaluate`; the model records and the `Stance`, `Role`, `Shape` and `Delivery` enums each have their own file. |
| `damage_sources.py` | `Damage/DamageSources` | The chain, aura, patch and buff-cast sources. |
| `damage_modifiers.py`, `at_modifiers.py` | `Damage/DamageModifiers`, `AtModifiers` | Click buffs, target debuffs and the archetype inherents. |
| `damage_plugins.py` | `Damage/DamagePlugins` | The default source and modifier lists, in the Python registration order. |
| `damage_reference.py` | `Damage/DamageReference` | The Mids-computed damage figures that stand in for the unported damage port. |
| `attack_profile.py` | `Chain/AttackProfiles`, `CanonicalJson` | The classifier and the canonical power reader. |
| `attack_chain.py` | `Chain/AttackChain` | The sequencer and the subset planner. |
| `pet_damage.py` | `Pets/PetDamage` | Summons, pets and the pet source. |
| `endurance_budget.py` | `Statistics/EnduranceBudgets` | The endurance and health budgets and the `totals.json` reader. |
| `power_names.py` | `Names/PowerNames` | The internal and display name resolver. |
| `chain_report.py`, `__main__.py` chain | `Chain/ChainReport`, `ChainCommand`, `PyJson` | Setup, rules, the text and JSON renderers and the command. |

The command's logic lives in Core as `ChainCommand`, like `CliRunner`, so the test projects can reach it and the coverage gate measures it.
`CliRunner` routes `chain` to it, as a case beside `rules` and `validate`.

### Printing floats

The report prints Python text, so `PyFloat` reproduces it instead of approximating it.
`Fixed` rounds the exact binary value half to even, which is what `format(x, ".1f")` does, and .NET's own formatter does not.
`Repr` gives the shortest text that reads back to the same double, in Python's layout: `1e-05`, `1e+16`, `1.0`.
`General` is `format(x, "g")`.
`Sum` is the `sum()` of Python 3.12 and later, which adds floats with Neumaier compensation, so a left-to-right loop would differ in the last digit.
JSON goes through `PyJson` rather than a source-generated context, because the output must keep `0` apart from `0.0`, escape every non-ASCII character, and keep the Python key order.

### Left as stubs

`PowerDps.Compute` still fails with `E15`, as `compute_power_dps` does.
Damage per activation is the Mids reference figure until the `FXGetDamageValue` port lands (#31).
Pet AI, form-locked auras and incarnate summons stay unmodelled, as in the Python (#70 to #73).

## Build files

`src/CohEngine.Core/BuildFile/` reads the two build formats and writes the modern one.
The Python it ports was `src/coh_engine/buildfile/`.

| Format | Reader | Notes |
| --- | --- | --- |
| `.mbd` | `Mbd.LoadMbd`, `Mbd.ParseMbd` | Plain JSON, read through `BuildFileJsonContext` into `MbdDocument`, then into `MbdBuild`. |
| `.mxd` | `Mxd.ReadMxd`, `Mxd.ReadMxdBuild` | A share block of hex-coded zlib, then the little-endian stream `BinaryCursor` reads. |
| Static indexes | `DbIndex` | `StaticIndex` to power name and to enhancement identity; negative indexes are dropped. |

The model keeps the engine's levels, not the file's.
A power's and a slot's stored `Level` is one more than the model's, so the reader subtracts one and the writer adds it back.
A placeholder entry (empty `PowerName`) keeps its stored level.
`LastPower` is raw on a `.mbd`.
The header `Level` is the character level minus one, stored as text, and a JSON number is accepted on read.
`.mxd` levels are the stored 0-based values, with no offset.

A `.mbd` has no `Chosen` flag, so `Mbd.PowersFromBuild` leaves `Chosen` true on every entry.
A pool sub-power that Mids grants without a pick (Translocation from Mystic Flight, Double Jump) therefore counts as one of the 24 picks, and a pick-count check can over-count a build that holds one.

The writer's byte contract, which `MbdWriterTests` pins: the committed tanker fixture build written back byte for byte, and hand-made documents written to exact text:

- Two-space indent, LF line endings, one final newline.
- UTF-8 without a BOM.
- Keys in the order the document types declare them, which is the order `json.dumps` was given.
- Every character past `~` as a lowercase `\uXXXX` escape (surrogate pairs as two), as `json.dumps` does with `ensure_ascii`.
  `System.Text.Json` has no built-in encoder for that, and a custom one needs `unsafe`, so `Mbd.Serialize` rewrites the relaxed-escaping output.
- `<`, `>`, `&`, `'` and `+` stay literal.

The document types use settable properties.
The source generator would write `default(T)` into an absent init-only property, which breaks the defaults an older file relies on.
Keys the Python reads with `obj["Key"]` are nullable in the document type and checked in `ParseMbd`, which raises `E118`.

The writer (`Mbd.WriteMbd`) walks a `BuildSpec` level by level, places added slots against the level schedule, and checks the result with `Mbd.CheckMbdInvariants` before returning it.
It keeps the Python's `E46` to `E49` and `E73` to `E78` codes, and their messages except for `E77` and `E78`, which name the Mids database and give other fixes.

Errors that the Python raised as a bare `ValueError` now carry codes `E110` to `E119`, each prefixing its message and ending in a fix clause:

| Code | Meaning |
| --- | --- |
| `E110` | A read ran past the end of a binary buffer. |
| `E111` | A 7-bit length prefix ran past five groups. |
| `E112` | A share block lacks its header or payload line, or the header is malformed. |
| `E113` | A share payload is not decodable: wrong format, bad hex, size mismatch or a zlib failure. |
| `E114` | The `.mxd` magic number is absent. |
| `E115` | The `.mxd` was saved by a newer version. |
| `E116` | A qualified-names `.mxd`, or a class UID the archetype table lacks. |
| `E117` | An enum ordinal or name is outside its table. |
| `E118` | A `.mbd` or dump file is unreadable: invalid JSON, a missing required key or the `BuiltWith` block missing. |
| `E119` | A length-prefixed string is not valid UTF-8. |

## Validating a `.mbd`

`validate <file>.mbd` works in the shipped CLI.
`CliRunner.Run` takes an `IMbdBuildSource`, and `Program.cs` passes `BuildFile/MbdBuildSource`.
The adapter resolves the file with `Mbd.ParseMbd`, `LoadMbdDb`, `PowersFromBuild`, `SlotsFromBuild` and `IoBoundsByNid`.
It hands the result to the registries as a `Registry/MbdValidationInput`.
Like `run_validate_mbd`, it passes the header `Level` text and `PowerSets` as written, because the `H-FMT` rules judge them as written.
With no source the command still reports the form as unavailable (E72).

A `.mbd` has no `Chosen` flag, so every entry resolves as chosen: a pool sub-power Mids grants without a pick counts as one of the picks, and a pick-count check can over-count a build that holds one.

The header `Level` keeps the form the file holds, as Python's `json` gives it: a string, a bool, an integer of any size or a float.
`H-FMT-003` prints its repr (`5.5`, `1e+30`, `True`), so `Level` as a number or bool reports the same finding as the Python.

Four inputs get a coded E118 where the Python does not:

| Input | Python | C# |
| --- | --- | --- |
| No `Level` key | E72 (missing key) | E118 |
| `Level` text that is not an integer | a bare `ValueError` | E118 |
| No `BuiltWith` block | an uncoded `ValueError` | E118 |
| `Level` null | a `TypeError` traceback | E118 |

These differences are deliberate: the Python does not report them as input errors.

A `.mbd` is read and validated against the shared files listed in `BuildPaths.MbdSharedFiles`, and `--slotting` also reads `Maths.mhd`.
The build embeds the copies under `tests/fixtures/` in `CohEngine.Core`, so `coh-engine validate <file>.mbd` works with no other file.
With `--mids-dir` the shared files are read from that directory instead, and `Maths.mhd` from its parent; one that is missing stops the command with E72.
`ask --build <file>.mbd` takes the same `--mids-dir` with the same default; both go through `Registry/BuildPaths`.
For a dump directory the default stays two levels above the build.
When that default holds none of the shared files, `validate` and `ask` stop with an E72 that names it and says to pass `--mids-dir`.
`tests/fixtures/cli/validate-mbd/` holds the Python output for each build file, and `MbdValidateTests` compares it byte for byte.
