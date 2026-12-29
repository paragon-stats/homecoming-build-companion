# Roadmap

The order of the work from today to v1.0.0, as steps.
The [PRD](PRD.md) says what the product is and holds the feature inventory; this page orders when each part lands.
GitHub milestones and issues track day-to-day state.

## Versioning

Conventional Commits drive the minor and patch versions, cut as signed tags and GitHub Releases by the `release` workflow.
The only explicit targets are the majors: **v1.0.0**, the command line and the terminal UI complete, and **v2.0.0**, the graphical UI at parity.

## Steps

The steps run in table order.
Running the published `win-x64` binary, not only tests, shows that an exit gate is met.
The exception is "Measure the goal", which ends with a results table.

| Step | Work | Needs | Exit gate |
| --- | --- | --- | --- |
| **1. Ship the binary** | #306: every release carries `coh-engine.exe`, with a [quick start](quick-start.md) | - | `coh-engine.exe`, downloaded from a release, passes its checksum and attestation checks and runs `--version`, `--help` and `validate` on a sample build |
| **2. Attack chain matches play** | F-08; the maintainer has yet to choose its issue | Ship the binary | The published binary's `chain` shows, for each target, the seconds with no attack ready and the split between single-target and group attacks. The maintainer has played a Bane and a Crab build planned by it and recorded whether they flow |
| **3. Evaluate, gate and grade** | #231 (F-16), then #311 (F-39, F-40), with #312 (F-41, F-42) beside it | Attack chain matches play; for #311, the maintainer's ruling on the first grading methods | The published binary runs `evaluate` on a reference build and writes its result file, `gate` passes that file, and `gate` refuses it after the build changes. It adds a reference build to the database, finds its grade again from a renamed copy, and refuses an unregistered grading method. It shows the enemies behind a four-star number and lists a reference build's team targets as met, missed or not measured |
| **4. Log link with paragon-stats** | F-23, F-38 | #231 from step 3, not the rest of that step; the export's field list agreed with paragon-stats; paragon-stats writing that export | The published binary reads a paragon-stats session export and compares the observed play with the plan |
| **5. Measure the goal** | The same tasks run by cheap and expensive AI models, with and without the engine; no issue yet | Log link with paragon-stats | A results table for each model, with and without the engine, that a second run reproduces |
| **6. Accuracy against Mids** | #109 first; then #39, #40, #31 (F-05, F-09); then the chain takes #31's damage figures (F-08, #274) | Measure the goal | The regenerated dumps carry the columns #22, #31, #39, #40, #71 and #73 need. The published binary's totals and per-power damage for each reference build match those dumps (F-28), and its chain plans use those damage figures |
| **7. Build features** | F-07, F-10, F-11, F-12 (#21), F-13, F-14, F-15, F-34 to F-37 | Accuracy against Mids | From the published binary: a build is scored against a goal, exemplared, compared with a starting build, optimized, and the accepted changes saved as a Mids file that Mids opens |
| **8. Terminal UI** | F-01 to F-16, F-34 to F-37, F-39 to F-42 on screen; F-24, F-25 | Build features | The published binary opens the terminal UI; a reference build is requested, reviewed, optimized and compared on screen, and each screen passes the grading matrix in [ui-design.md](style-guides/ui-design.md) |
| **9. Vault** | F-17 to F-22 | Terminal UI; the security baseline merged | The published binary imports a downloaded vault build file, and, with the player's token, fetches a character, compares it with the plan and lists what is still to buy |
| **10. Data current** | #20, #22 (F-26, F-29) | Vault; #109 | The published binary installs a newer Homecoming database from canned fixtures and skips an older one. The older `.mxd` samples exist as current-format Mids files, converted once, and the `.mxd` reader and its error codes are deleted |
| **11. v1.0.0** | F-28: the verification set; #63, #64 | Data current; the capture gates need the log link | One reference build per archetype matches the Mids reference dumps and passes every check, run from the published binary. The two in-game captures pass, read by paragon-stats and given to the published binary as session exports: #63, observed combat numbers against computed ones, and #64, the exemplar set-bonus rule |

The maintainer set the order of steps 1 to 8 on 2026-12-26.
Steps 9 to 11 keep the order they had before.

- The log link compares play with the plan, because scoring a build against a goal (F-07) comes later, with the build features.
- Grading joined step 3 on 2026-12-28, because it uses the checks `evaluate` runs. Step 6 changes the damage figures, so every stored build is measured again after it.
- Team targets (F-42) joined step 3 the same day. They use F-07's existing scoring code; F-07's own command stays in step 7.
  The chance-to-hit target is reported as not measured until F-37 adds the level-difference table in step 7.
- Replacing Dependabot with Renovate is off the main line and holds up no step.

### Already done

- The product definition: #272.
- The clean-up: #177 to #183. The `.mxd` reader stays until #22.

### Gates that wait on the maintainer

The two in-game captures in the v1.0.0 step need the maintainer to record play sessions; no CI runner can launch the game.
paragon-stats reads each capture and the engine receives it as the session export, so both gates also wait on the log link and on paragon-stats writing that export.
Until they are taken, each report on v1 names them as not verified.

- #63: combat numbers observed in a captured log against the engine's computed ones.
- #64: an exemplared capture that settles whether set bonuses drop at the set minimum or at three levels below it.

## After 1.0

1. **Suite database**: a local database, after both products' v1 releases, that turns the two tools into a suite managing characters, inventory and builds. The graded builds come earlier, in step 3.
2. **v2.0.0, graphical UI**: parity with the [PRD feature inventory](PRD.md#feature-inventory) in the graphical UI.
    Every v1 row's acceptance criteria pass there, demonstrated by running the published binary.

The later rows of the inventory (F-30 to F-33, and #41, #70 to #73, #115 to #125, #35 to #37) have no step yet; PRD open question 4 asks which release takes them.
