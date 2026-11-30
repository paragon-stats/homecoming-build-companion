# Roadmap

The sequence from today (v0.36.1) to v1.0.0, as checkpoints (CP).
The [PRD](PRD.md) says what the product is and holds the feature inventory; this page orders when each part lands.
GitHub milestones and issues track day-to-day state.

## Versioning

Conventional Commits drive the minor and patch versions, cut as signed tags and GitHub Releases by the `release` workflow.
The only explicit targets are the majors: **v1.0.0**, the command line and the terminal UI complete, and **v2.0.0**, the graphical UI at parity.

## Checkpoints

Every exit gate is shown by running the published `win-x64` binary, not only by tests.

| CP | Spine | Needs | Exit gate |
| --- | --- | --- | --- |
| **CP0 Product defined** | #272 | - | The PRD, this roadmap and the style guides are merged; the published binary still runs `--version` and `--help` |
| **CP1 Clean-up** | The clean-up pull requests (no change to output; command consistency; Python-exact helpers replaced); closes #177 to #183. The `.mxd` reader stays until CP10 | CP0 | Every capture regenerated from C# and each difference explained; the published binary's `validate --format json` output on the reference builds is diffed against the previous release and every delta explained |
| **CP2 Evaluate and gate** | #231 (F-16) | CP1 | The published binary runs `evaluate` on a reference build and writes its result file, `gate` passes that file, and `gate` refuses it after the build changes |
| **CP3 Renovate** | Renovate replaces Dependabot (plan stage 5) | CP2 | A shipped-package update cuts a patch release whose published binary runs `--version` and whose SBOM is attached |
| **CP4 Reference dumps regenerated** | #109 | CP3 | The regenerated dumps carry the columns #22, #31, #39, #40, #71 and #73 need, and the published binary's totals for each reference build match them (F-28) |
| **CP5 Engine accuracy** | #39, #40, #31 (F-05, F-09); the chain takes #31's damage figures (F-08, issue to be opened) | CP4 | The published binary's totals and per-power damage for each reference build match the Mids reference dumps, and its chain plans use those damage figures |
| **CP6 Build features** | F-07, F-10, F-11, F-12 (#21), F-13, F-14, F-15, F-34 to F-37 | CP5 | From the published binary: a build is scored against a goal, exemplared, compared with a starting build, optimized, and the accepted changes saved as a Mids file that Mids opens |
| **CP7 Terminal UI** | F-01 to F-16 and F-34 to F-37 on screen; F-24, F-25 | CP6 | The published binary opens the terminal UI; a reference build is requested, reviewed, optimized and compared on screen, and each screen passes the grading matrix in [ui-design.md](style-guides/ui-design.md) |
| **CP8 Suite link** | F-23, F-38 | CP7; the export's field list agreed with paragon-stats; paragon-stats writing that export | The published binary reads a paragon-stats session export and compares the observed results with a build's goals |
| **CP9 Vault** | F-17 to F-22 | CP8; the security baseline merged | The published binary imports a downloaded vault build file, and, with the player's token, fetches a character, compares it with the plan and lists what is still to buy |
| **CP10 Data current** | #20, #22 (F-26, F-29) | CP9 | The published binary installs a newer Homecoming database from canned fixtures and skips an older one. The older `.mxd` samples exist as current-format Mids files, converted once, and the `.mxd` reader and its error codes are deleted |
| **CP11 v1.0.0** | F-28: the verification set; #63, #64 | CP10; the capture gates need CP8 | One reference build per archetype matches the Mids reference dumps and passes every check, run from the published binary. The two in-game captures pass, read by paragon-stats and given to the published binary as session exports: #63, observed combat numbers against computed ones, and #64, the exemplar set-bonus rule |

The checkpoints run in table order.
Issue #109 unblocks #22, #31, #39 and #40, so CP4 comes before CP5 and CP10.
The conversion in #22 and the `.mxd` reader's deletion happen in CP10, before v1.0.0.

### Gates that wait on the maintainer

The two in-game captures in CP11 need the maintainer to record play sessions; no CI runner can launch the game.
paragon-stats reads each capture and the engine receives it as the session export, so both gates also wait on CP8 and on paragon-stats writing that export.
Until they are taken, each report on v1 names them as not verified.

- #63: combat numbers observed in a captured log against the engine's computed ones.
- #64: an exemplared capture that settles whether set bonuses drop at the set minimum or at three levels below it.

## After 1.0

1. **Suite database**: a local database, after both products' v1 releases, that turns the two tools into a suite managing characters, inventory and builds.
2. **v2.0.0, graphical UI**: parity with the [PRD feature inventory](PRD.md#feature-inventory) in the graphical UI.
    Every v1 row's acceptance criteria pass there, demonstrated by running the published binary.

The later rows of the inventory (F-30 to F-33, and #41, #70 to #73, #115 to #125, #35 to #37) have no checkpoint yet; PRD open question 4 asks which release takes them.
