# homecoming-build-companion: product requirements

This document says what the product is, who it serves, and what each feature must do to count as delivered.
Where another document disagrees with it, this one wins.
The order of the work is in the [roadmap](ROADMAP.md); the rules the code and screens are held to are in the [style guides](style-guides/README.md).

## Problem statement

AI build advice cannot be trusted.
An AI assistant asked for a build produces plausible powers, slots and numbers that are illegal or wrong in game, and a player cannot tell without rebuilding it by hand in Mids.

## Evidence

- A Titan Weapons and Bio Armor Scrapper build an AI assistant produced as a benchmark failed in concrete ways.
  Its format and process failures are recorded as lessons L1 to L8 in [build-creation.md](style-guides/build-rules/build-creation.md).
  The strategic choices it missed, against four community builds of the same pairing, are in [the case study](lessons-tw-bio-scrapper-v1-vs-experts.md).
- Further evidence, such as how often AI builds fail and in which ways: TBD - needs a decision.

## Users

v1 serves:

- the maintainer, planning their own builds across several accounts and characters, with an AI assistant;
- other players who use an AI assistant;
- players without an AI assistant, who run the tool directly.

Not for, in v1: build authors who publish builds.

## The job to be done

Request, review and optimize a build, with or without an AI assistant, and compare it with a starting build.
In the maintainer's words, the terminal UI is to "Request, review, and optimize a build with or without AI included. Comparing a starting build is also an MVP feature."

## Proposed solution

A local engine that computes a build's numbers the way Mids does, checks them against the game's rules, and says plainly what is wrong and how to fix it.
It is reached three ways: a command line and terminal UI (v1), an MCP server and the `ask` command for AI assistants (both exist today), and a graphical UI (v2).
A build reaches the player as a Mids file only; Mids remains the editor, and Sidekick already opens Mids files.

Versions:

- **v1** is the command line and the terminal UI, complete.
- **v2** is the graphical UI at parity with the v1 feature inventory, plus anything deliberately added.

In the maintainer's words:

> The alternative is mixing too much between TUI and GUI and there's also the added question of keeping fidelity when working through that.
> Without a full TUI release, the TUI and GUI features could get messy and cause features to drop

## Key hypothesis

If every number and rule a player or an AI assistant relies on comes from the engine, and the engine matches the game and Mids, then a build the product delivers is legal.
Its stated numbers then hold in game.

## Success measure

**Verified against the game:** each feature's numbers match the game or Mids on a fixed set of sample builds and captured logs, measured by tests and by running the published binary.

The verification set that defines v1 as verified is one reference build per archetype, held in the repository's reference set.
Each matches the Mids reference dumps on totals and passes every check.
The reference set holds builds for three archetypes today (`samples/builds/reference/`: arachnos-soldier, corruptor, tanker).
For each missing archetype, the assistant proposes one candidate from the community sample builds already in the repository, credited to its author, with the build's goal.
The maintainer approves the list before any candidate is adopted into the reference set.

## Non-goals

- Servers other than Homecoming.
- PvP builds and PvP statistics; PvP-only bonuses are never counted.
- Any hosted service: no web site, accounts, cloud storage or build-sharing service. Everything runs on the player's machine.
- macOS.
- Free-form build editing. The player accepts or rejects proposed changes; Mids remains the editor.
- `.mxd` build files. The product never accepts them.
  The old `.mxd` reader is reached only by tests; it converts the older sample builds once (#22, F-29) and is deleted after that conversion, not before.
- A combat-log reader inside the engine. Log reading belongs to paragon-stats.
  The reader here is reached only by tests, is deleted, and is replaced by reading paragon-stats' session export (F-23).
- A design taken from Sidekick, a community planner. It is never a design reference.

## Feature inventory

The inventory is the parity record: v2 is done when every v1 row passes its acceptance criteria in the graphical UI.
"v1 terminal" gives the state today.
Rows marked "later" are kept, but not for v1.

| id | feature | outcome | acceptance criteria | v1 terminal | v2 graphical | issues |
| --- | --- | --- | --- | --- | --- | --- |
| F-01 | Request a reference build without AI | The player gets a starting build for the archetype, powersets and goal they choose, with no AI client | Given an archetype, primary, secondary and goal that the reference set covers, when the player asks for a build, then the matching reference build opens for review, comparison and adjustment. Given a combination the set does not cover, the product says so and names the combinations it holds | Not started; the reference set holds three archetypes | Parity | |
| F-02 | Request a build with an AI assistant | The player's AI assistant answers build questions with the engine's numbers, not its own | Given a connected AI client, when it asks for any number the engine computes, then the answer comes from an engine tool and equals the engine's own result for the same build. The tools follow [the MCP tool rules](style-guides/mcp-server.md) | `mcp` (nine tools) and `ask` exist; no screen | Parity | |
| F-03 | Check a build's legality and hard limits | The player knows whether the build is legal in game, and what to change if not | Given a build, when it is checked, then every enhancement-legality and hard-limit finding is reported with its rule id, the expected and actual values and a fix, and the result is 1 on an error, 2 on warnings only, otherwise 0. The rules checked can be listed | `validate` and `rules` exist; no screen | Parity | |
| F-04 | Check slotting efficiency | The player knows which slots are wasted or weak | Given a build, when slotting is checked, then over-slotting past Enhancement Diversification and the slotting preferences are reported as findings with fixes | `validate --slotting` exists; no screen | Parity | |
| F-05 | See a build's totals and set bonuses | The player knows the build's defense, resistance, recharge and other totals, capped and uncapped, and what each set bonus gives | Given a reference build, its totals equal the Mids reference dump's totals; a set's bonuses are given per piece count with resolved magnitudes | `score` exists, and the `totals` and `set_bonus_lookup` tools; no screen | Parity | #39, #40 |
| F-06 | Check a stated number | The player can confirm or refute a number someone claims for the build | Given a claim such as a ranged defense value, when it is checked, then a matching claim passes and a wrong one fails with the actual value | `validate --expect` exists; no screen | Parity | |
| F-07 | Score a build against a goal | The player knows how far the build is from its goal | Given a build and a goal profile, when it is scored, then each of the goal's targets is reported as met or missed with the build's value and the target | Code exists, no command | Parity | |
| F-08 | Plan attack chains | The player knows the best repeatable attack chain the build can afford, per stance | Given a build, when chains are planned, then one plan per stance is returned with its rotation, cycle time and damage per second, the same as the engine's chain output for that build. Each attack's time in the cycle, and the chain's endurance drain, use Arcanatime-rounded activation times. In v1 the chain takes each attack's damage from F-09 instead of the Mids dump's figure | `chain` exists and already applies Arcanatime to the cycle and the drain; it reads damage per activation from the dump; no screen | Parity | #274 |
| F-09 | See per-power damage and DPS | The player knows each attack's damage and damage per second | Given a reference build, each attack's damage per activation and damage per second match the Mids reference dump, with damage per second computed on the Arcanatime-rounded activation time | Code exists as a placeholder: power DPS refuses with `E15` until the damage calculation is ported; no command | Parity | #31 |
| F-10 | See the build exemplared | The player knows what the build keeps at a lower level | Given a build and an exemplar level, the totals and the set bonuses kept match the Mids model, and the result says it is Mids-modeled. The in-game capture for the set-bonus rule is a v1 exit gate; it is read by paragon-stats and reaches the engine as its session export, so it depends on F-23 | Code exists (exemplar window), no command | Parity | #64 |
| F-11 | Name a power the way the player knows it | The player can name a power or powerset as the game or Mids shows it and the product finds it | Given a power's display name or full name, the product resolves it to one power, or lists the candidates when the name is ambiguous | Code exists (power-name resolution), no command | Parity | |
| F-12 | Optimize a build | The player gets proposed slotting changes that move the build toward its goal | Given a legal build and a goal, the optimizer proposes changes; the build after the changes is legal and scores no worse against the goal | Not started | Parity | #21 |
| F-13 | Compare with a starting build | The player sees what changed between two builds and what it does to the numbers | Given two builds of one character, the product lists the differences in powers, slots and enhancements, and the change in each total and goal target | Not started | Parity | |
| F-14 | Apply suggested changes and save a Mids file | The player turns accepted proposals into a build Mids opens | Given proposed changes from the optimizer or an AI, the player accepts or rejects each one; the saved file opens in Mids with exactly the accepted changes | Code exists (`.mbd` writer), no command | Parity | |
| F-15 | Enhancement-state report | The player knows which enhancements are crafted at a level, which are boosted to 50+5, and which are attuned | Given a build, the report lists every enhancement with its state and level, and each count matches the build file. In the maintainer's words: "a standard report window to show which IOs are regular crafted at a specific level, when they're boosted to 50+5, and when they're attuned" | Not started | Parity | |
| F-16 | Evaluate a build and gate its delivery | The player knows a build passed every required check before it is delivered | `evaluate` runs every required check and always writes a result file; it exits 1 on errors or a step that could not run, 2 on warnings only, 0 when clean. `gate` re-hashes the same folders, refuses a stale or changed build and a result file for a different build with its own error code, and matches the engine version exactly after removing the build-metadata suffix | Not started | Parity | #231 |
| F-17 | Import a vault build download | The player uses the build the Homecoming Vault exports for a character, with what is slotted | Given the vault's build download for a character, the product reads it as a build that every other feature accepts: each power with the level it was taken and its slot count, and each slotted enhancement with its level and combine count. The download works only when the character's owner has switched on the vault's per-character setting that allows build download and export; when the vault refuses it, the product says so and tells the player to switch that setting on. Neither the download nor the API gives the level each slot was placed, so the import leaves slot levels unset | Not started; the download's fields are known | Parity | |
| F-18 | Fetch from the vault with the player's token | The player loads their own characters' data without downloading files | Given the player's token in an environment variable or the operating system's secret store, the product fetches read-only data: the character list, inventory, badges and auction prices. The token's build endpoint returns power picks and the level each was taken, never enhancements or slots, so what is slotted comes from F-17's download. The vault sends no rate-limit header, so the product paces its own requests. The token never reaches a log, result file, tool result or model prompt. Data freshness and terms of use: TBD - needs a decision. Built only after the security baseline is merged; the MCP server stays offline | Not started | Parity | |
| F-19 | Compare the plan with what is slotted in game | The player sees where the character differs from the planned build | Given a plan and the character's build download (F-17), the product lists every slot whose enhancement differs or is missing. When the download is refused, the product says so and tells the player to switch on the character's build download setting. Slot placement levels are not compared, since no vault source gives them | Not started | Parity | |
| F-20 | List what is still to buy | The player knows which enhancements the plan needs that the character does not hold | Given a plan, the character's slotted enhancements from the build download (F-17) and its inventory from the API with the player's key (F-18), the list holds exactly the planned enhancements neither slotted nor in the inventory | Not started | Parity | |
| F-21 | Price the shopping list | The player knows roughly what the remaining enhancements cost | Given the list from F-20, each item carries a price from the market-wide auction history the API returns with the player's key, and an item with no history says so | Not started | Parity | |
| F-22 | Use earned accolades and badges | The build's numbers count the accolades and badges the character has earned | Given the character's earned accolades and badges, read from the API with the player's key, the totals include them, and an unearned one is not counted | Not started | Parity | |
| F-23 | Compare observed play with the plan | The player sees whether the build performs in play as planned | Given a paragon-stats session export and a build, the product compares the observed play with the plan. Each product works alone; the comparison appears only when both are present. Reading the export is a dependency of the v1 exit gates in F-10 and F-28. The export is one JSON file per session with a schema version field, holding the session's identity, totals, rates and per-power figures, read with source-generated JSON. The exact field list: TBD - written when this feature is built | Not started | Parity | |
| F-24 | Choose a theme | The player picks one of the built-in looks | Given the built-in themes, the player can pick one by name and every screen uses it; it passes the grading matrix in [ui-design.md](style-guides/ui-design.md) | Not started | Parity | |
| F-25 | Add a theme from a file | The player adds a look without a new release | Given a theme file in the format of [ui-design.md](style-guides/ui-design.md), the product loads it by name with no rebuild, and refuses an invalid file, or one named like a built-in theme, with a coded error | Not started | Parity | |
| F-26 | Keep game data current | The product's numbers follow Homecoming's patches | Given a newer Homecoming database, it is downloaded, verified by hash and installed, and an older or equal one is skipped. The game's own data is extracted from the City of Data export into `data/canonical/` | `extract-canonical` exists; the database updater is not started | Parity | #20 |
| F-27 | See what a patch changed | The player knows when a power or powerset last changed | Given the patch timeline, the product lists the entries that touch a named power or powerset, newest first | `patch-notes` exists (builds the timeline); no query, no screen | TBD - needs a decision | |
| F-28 | Numbers checked against Mids and the game | The player can rely on the numbers because they were measured | Every reference build matches the Mids reference dumps on totals and passes every check, and the set holds one approved build per archetype. The in-game capture comparing observed combat numbers with computed ones is a v1 exit gate; paragon-stats reads the capture and the engine reads its session export, so the gate depends on F-23 | Partly: parity tests run against the dumps; captures not taken | Parity | #109, #63 |
| F-29 | Legacy sample builds in the current format | The sample builds load in current Mids | A one-time conversion: every older `.mxd` sample build exists as a current-format Mids file, converted with the existing reader; after it, the `.mxd` reader and its error codes are gone from the code | Not started; the reader exists | Not applicable: a one-time task | #22 |
| F-30 | Incarnate Lore pets in the numbers | The build's numbers include Lore pets | Given a build with a Lore incarnate, its pets' contribution matches the Mids reference dump | Later | TBD - needs a decision | #41 |
| F-31 | Chain planner refinements | Chains account for hit chance, team buffs, pets, repeats, form switches and linked resistance debuffs | As written in each issue | Later | TBD - needs a decision | #70, #71, #72, #73 |
| F-32 | Rules reviewed against player guides and Mids 4.0 | Each rule area is checked against what experienced players and Mids 4.0 say | Each review issue records its findings and the issues they open | Later | TBD - needs a decision | #115, #116, #117, #118, #119, #120, #121, #122, #123, #124, #125 |
| F-33 | Dominator rules and powerset profiles | Dominator builds get archetype-specific rules | As written in each issue | Later | TBD - needs a decision | #35, #36, #37 |
| F-34 | See how much room each set bonus has left | The player sees which set bonuses are capped and which still have room | Given a build, when the set bonuses are listed, then each bonus the build holds shows how many copies it has, which power and set piece count each copy comes from, and how many more copies would still count before the game's limit of five identical bonuses stops them. A bonus at the limit is marked capped, and one below it shows its remaining room. The copy counts agree with the totals in F-05 | Not started | Parity | |
| F-35 | List the free wins first | The player takes the changes that cost nothing before weighing any trade-off | Given a legal build, when changes are suggested, then the changes that improve at least one of the build's numbers and worsen none are listed first and apart from the rest. Each one names the number it improves, and applying all of them leaves every number equal or better. Builds on the changes F-12 proposes; the list is a subset of them, in the same accept-or-reject flow as F-14 | Not started | Parity | |
| F-36 | Limit re-slotting options by rarity | A player on a budget sees only options they can afford | Given a build and a rarity setting of any, excluding the rarest and player-versus-player sets, or common and uncommon only, when re-slotting options are suggested, then no option uses an enhancement or set outside the chosen setting. The default is any. The setting applies to the suggestions of F-12 and F-35, and the result says which setting was used | Not started | Parity | |
| F-37 | Set the foe's level offset | The player sees the numbers that depend on the enemy's level against the level the player plans to fight | Given a foe level offset relative to the character, when a number that depends on the foe's level is computed, then it is computed at that offset. Hit chance against a foe and damage against a foe are two such numbers. Every result names the offset it used. When no offset is given, the result says it used the default. The base to-hit against an even-level foe is 0.75, `BaseToHit` in the Mids dump's `server_data.json`. The effect of each offset on hit chance and damage needs the game's table of to-hit and damage multipliers by level difference. No file under `data/canonical` holds it: `tables/` holds each class's modifiers by the character's own level. The engine has no such table either, so the feature first adds it to the extract | Not started | Parity | |
| F-38 | Compare what hit the character with what the build resists | The player sees whether the damage the character takes in play is covered by the build's resistance and defence | Given a paragon-stats session export (F-23) and a build, when the two are compared, then for each damage type the character took, the product shows the damage taken, the build's resistance and defence to that type, and a finding where the build is weak against a type that hurt. Each finding carries the number of sessions in which it recurs, and findings are ordered by that number, so advice rests on more than one session. This needs the export to carry damage taken by type and recurrence counts, which paragon-stats' export inventory is adding. When the export lacks them, the product says the export lacks damage taken by type or recurrence counts, names which, and shows no finding | Not started; waits on F-23 and the export's added fields | Parity | |
| F-39 | Grade a build with a fixed method | Every build is graded the same way, whoever or whatever asks | Given a build and a registered grading method, when it is graded, then the grade comes from the engine and names the method, its version, the game database version and the reference build. The method list is compiled into the program and never read from a file at run time, and a grade uses only the built-in game files. No command, option or AI tool accepts a weight, a formula, an assumption or a play style, and an unknown method is refused with the registered ones listed. A released method version never changes. A build's play style comes from a rule over its powers. A grade differs from F-07, which reports each goal target as met or missed | Not started; the engine has four metrics and no grade | Parity | #311 |
| F-40 | Look up graded builds | The player or their AI assistant finds a build's stored grade instead of working it out again | Given the sample builds, when one is added, then it is measured once and its measurements are stored. The same build under another file name finds the same grade, and stored builds can be ranked by method, level, archetype and play style. An unmeasured build is reported as not measured, never estimated. A result from another game database, engine or method version is reported as out of date and left out of rankings. A result identifies a build by its content hash and its path under `samples/builds/`, never by the name or comment text inside the file. AI tools only read. The build files stay the master copy, and the database is generated from them | Not started | Parity | #311 |
| F-41 | See which enemies a number is measured against | The player or their AI assistant sees the content profile behind any end-game number | Given a content name, when its profile is asked for, then the command line and a read-only MCP tool return its enemies, their chance to hit, the defense their attacks are checked against and the damage types, the assumptions behind those shares, the star level and the game data version. A default task force and its four-star version are separate profiles, and one is never returned for the other. Unknown content is refused with the known ones listed. Every end-game result names its profile | Not started; the figures are in [end-game-content.md](end-game-content.md) | Parity | #312 |
| F-42 | See how a build meets its team targets | The player can check why an end-game build should work on a team | Given a build and an archetype's branch and role, when the build is checked against the [team targets](team-targets/README.md), then each target is reported as met or missed with the build's value, the powers and enhancements that supply it, the content profile or cap that sets it or that it is a planning estimate, and what the team is taken to supply. The result names the game data version and says when no four-star play has tested the targets. The command line and a read-only MCP tool give the same result. The targets are compiled into the program and never read from a file at run time: no option or AI tool accepts another value, and an archetype with no approved targets is reported as having none. A target the engine cannot compute yet is reported as not measured: the chance to hit an enemy of another level waits on F-37. Extends F-07 | Not started; targets approved for one branch of one archetype | Parity | #312 |

### Not product features

These open issues are housekeeping and are not in the inventory: #54, #57, #58, #66, and #177 to #183 (analyzer findings enforced in the clean-up).
Issue #272 writes this document.
The `source-manifest` command indexes the private forum captures for the maintainer and is tooling, not a player feature.

## The suite link

homecoming-build-companion and paragon-stats are a suite.
In the maintainer's words:

> This is a suite of programs. Those can be features that are available if both are installed.
> The intended use case would be hooking into it and comparing real world data against the build goals and targets.

- paragon-stats writes a session summary file; this product reads it and compares observed play with the plan (F-23).
  The file is one JSON document per session with a schema version field, holding the session's identity, totals, rates and per-power figures, read with source-generated JSON.
  The same file is how paragon-stats stores its session history. The exact field list is written when F-23 is built.
- Each product works alone; the comparison appears when both are present.
- The engine's v1 exit gates for #63 and #64 measure from captured combat logs, which paragon-stats reads and the engine receives as the session export.
  paragon-stats' session export, and F-23 reading it, are therefore a dependency of this product's v1 release.
- In v1 the two products share data only through files: a session export file and build files.
- The database of graded builds is part of v1 (F-40). It is generated from the build files, and only this product uses it.
- The suite database for characters, inventory and session logs, and the management features built on it, come after both v1 releases and before the graphical v2.
- Both products share one look, built from one design system; the [UI design guide](style-guides/ui-design.md) and its grading matrix apply to every screen.
  A Silver Age Hero and Villain pair is the preferred direction, and a modern skin is explored as a third.

On the suite database, in the maintainer's words:

> Remember that there's a deliverable to load the log data to a sqlite database or other lightweight solution to progress these individual tools to a suite to manage characters, inventory, and builds.

On the database of graded builds, in the maintainer's words:

> to correctly rate and evaluate this needs to be in a searchable database that keeps the outcomes consistent and doesn't allow AI to get a request for it and create a new grading system.
> This is about normalizations to evaluate the builds objectively.

## Technical notes and risks

- The engine is a .NET 10 native AOT binary for `win-x64`. It mirrors Mids, so its numbers are only as right as Mids; F-28's in-game captures test that.
- The Mids reference dumps must be regenerated once with the columns #22, #31, #39, #40, #71 and #73 need (#109) before those issues can start.
- The vault API is read-only and uses a bearer token with the scopes characters, badges, auction, inventory, supergroups and builds.
  Its documentation is public at <https://hcvault.cityofheroes.dev/api/v1/docs>; token handling follows the [security baseline](style-guides/security.md).
- The in-game captures for #63 and #64 wait on the maintainer recording sessions; no machine can take them.
  They also wait on paragon-stats' session export, through which the engine receives them.
- Six code areas are reached only by tests today.
  The `.mbd` writer (F-14), profile scoring (F-07), the exemplar window (F-10), power-name resolution (F-11) and power DPS (F-09) are v1 features.
  The `.mxd` reader is deleted after #22's one-time conversion.

## Open questions

1. The vault's data freshness and terms of use (F-18).
2. The exact field list of the session export shared with paragon-stats (F-23); its shape is decided.
3. The approved list of reference builds, one per missing archetype, proposed from the community sample builds (F-01, F-28).
4. Which release takes the later rows, and whether the graphical UI covers them (F-27, F-30 to F-33).
5. Further evidence for the problem statement beyond the case study.
6. The first grading methods: their weights, assumptions and reference builds (F-39).

Each remaining "TBD" cell in the inventory is settled with the maintainer when the feature that needs it is picked up.

## Decisions log

| # | Decision | Answer | Source |
| --- | --- | --- | --- |
| 32 | How `gate` detects stale data | `gate` takes the same folders as `evaluate` and re-hashes them; no path is stored in the result file | Approved plan |
| 33 | A result file for a different build | Refused with its own error code | Approved plan |
| 34 | `evaluate` exit code | 1 errors or a step that could not run, 2 warnings only, 0 clean; the file is always written | Approved plan |
| 35 | Engine version match | Exact after removing the build-metadata suffix | Approved plan |
| 39 | Test-only code areas | Each classified as a v1 feature, a later feature or a non-goal; only non-goals are deleted | Approved plan; classification from the interview |
| 40 | Optimizer #21 | Back in v1, reversing the plan's earlier "later" | Interview, 2026-11-28 |
| 41 | Python-shaped output | Replaced everywhere, with every capture regenerated from C# | Approved plan |
| 45 | Homecoming vault | The file import and token-based fetching are both v1 features | Approved plan |
| 46 | Sidekick | Mids file only; nothing is built for Sidekick unless a check of sample builds shows a loss that matters | Approved plan |
| 47 | Visual identity | A Silver Age Hero and Villain pair, plus a modern skin explored as a third; all palettes and components original | Approved plan; interview |
| - | Version path | v1 terminal complete, then v2 graphical at parity | Interview, 2026-11-28 |
| - | Local database (for builds, superseded by "Build database", 2026-12-28) | After both v1 releases, before v2 | Interview, 2026-11-28 |
| - | Editing | Apply suggested changes only; no free-form editing | Interview, 2026-11-28 |
| - | Theme names | Built-in theme names are reserved | Interview, 2026-11-28 |
| - | #22 and the `.mxd` reader | "Convert once, then delete": the older samples are converted with the existing reader, then the reader is deleted; the product never accepts `.mxd` files | Maintainer, 2026-11-28 |
| - | Session export format | One JSON file per session with a schema version field, holding identity, totals, rates and per-power figures, read with source-generated JSON; it is also paragon-stats' session history. The field list is written when F-23 is built | Maintainer, 2026-11-28 |
| - | #31 scope | "Bring the chain work in too": #31 computes damage per activation and per second on Arcanatime-rounded activation time, and Arcanatime on whole chains and on endurance drain is v1 work. The planner already applies it to the chain cycle and drain; feeding #31's figures into the chain needs an issue. #70 to #73 stay later | Maintainer, 2026-11-28 |
| - | Reference set | The assistant proposes one community sample build per missing archetype, credited and with its goal; the maintainer approves the list before adoption | Maintainer, 2026-11-28 |
| - | Vault response content | The token's build endpoint returns power picks and the level each was taken, never enhancements or slots. Slotted enhancements, with level and combine count, come only from the build download, which needs the owner's per-character build download setting. No source gives slot placement levels, and no response carries a rate-limit header | Maintainer, 2026-11-28 |
| - | Checkpoint order (superseded by "Roadmap order", 2026-12-26) | Build features, terminal UI, suite link, vault, game data current, then v1.0.0 | Maintainer, 2026-11-28 |
| - | Where #63 and #64 measure from | paragon-stats reads the captured combat logs, and the engine receives them as its session export; the export and F-23 are a dependency of the v1 exit gates | Maintainer, 2026-11-28 |
| - | Roadmap order | Ship the binary (#306), make the attack chain match play, evaluate and gate (#231), the log link with paragon-stats, measure the goal, accuracy against Mids, build features, then the terminal UI. Vault, game data current and v1.0.0 follow in the order they had. The log link compares observed play with the plan. Renovate is off the main line. Supersedes "Checkpoint order" | Maintainer, 2026-12-26 |
| - | Build database | In v1, with fixed grading methods an AI assistant can use but not change (F-39, F-40). Characters, inventory and session logs stay in the later suite database. Built in roadmap step 3, which extends "Roadmap order"; the log link waits only for #231 | Maintainer, 2026-12-28 |
| - | End-game targets | Team targets per archetype, branch and role, measured against named content profiles, shown to the player and to AI assistants through the MCP server. Every archetype gets a page; epic archetypes get one entry per branch or form (F-41, F-42). Built in roadmap step 3, beside the build database | Maintainer, 2026-12-28 |
