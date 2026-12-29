# Documentation

Every page under `docs/`, by subject.
The binding rules are in the [style guides](style-guides/README.md).

## Product

- [quick-start.md](quick-start.md): download `coh-engine.exe`, check the file and validate a build with it.
- [PRD.md](PRD.md): what the product is, who it serves, and the feature inventory each release is measured against.
- [ROADMAP.md](ROADMAP.md): the steps to v1.0.0 and their exit gates, and what comes after.

## Game mechanics and build strategy

- [archetypes.md](archetypes.md): what an archetype sets, and its caps.
- [attack-chains.md](attack-chains.md): attack chains that repeat without gaps.
- [build-file-format.md](build-file-format.md): the three MidsReborn build formats and the JSON build schema.
- [build-types-and-goals.md](build-types-and-goals.md): build goals and what each optimizes for.
- [canonical-data-shape.md](canonical-data-shape.md): the shape of the game data under `data/canonical/`.
- [ed-and-multipliers.md](ed-and-multipliers.md): Enhancement Diversification and the multiplier tables.
- [enhancements-and-io-sets.md](enhancements-and-io-sets.md): enhancement types and IO set bonuses.
- [end-game-content.md](end-game-content.md): the enemies in four kinds of end-game content, with their chance to hit and damage types.
- [game-design.md](game-design.md): why a good build is a set of choices for a role and content, not the largest totals.
- [incarnates.md](incarnates.md): the Incarnate slots Homecoming enables and their tiers.
- [min-maxing.md](min-maxing.md): pushing each build lever to its limit within the hard limits.
- [powers-and-effects.md](powers-and-effects.md): power records and their effects.
- [procs.md](procs.md): how procs fire and scale.
- [proc-strategy.md](proc-strategy.md): proc-loaded slotting beyond the mechanics.
- [slotting-and-leveling.md](slotting-and-leveling.md): the power-pick and slot schedule, and exemplar mechanics.
- [survivability-planning.md](survivability-planning.md): the layers of survivability and the planning figures for enemies.
- [team-targets/README.md](team-targets/README.md): the parts and rules of a team target, and which archetypes have approved ones.
- [team-targets/arachnos-soldier.md](team-targets/arachnos-soldier.md): the targets for the Arachnos Soldier.
- [lessons-tw-bio-scrapper-v1-vs-experts.md](lessons-tw-bio-scrapper-v1-vs-experts.md): a case study of one build against seasoned players' builds.

## Engine

- [engine/dotnet-port.md](engine/dotnet-port.md): the .NET port of the build engine.
- [engine/mids-port-spec.md](engine/mids-port-spec.md): the MidsReborn engine port specification.
- [engine/mids-4-alignment.md](engine/mids-4-alignment.md): what comes from game data and what Mids Reborn 4.0 keeps built in.
- [engine/chain-planner.md](engine/chain-planner.md): how the engine picks an attack chain a build can afford.
- [engine/mcp-server.md](engine/mcp-server.md): the MCP server's tools and `validate --expect`.
- [engine/ai-clients.md](engine/ai-clients.md): the chat clients `ask` uses.
- [engine/ai-anthropic-client.md](engine/ai-anthropic-client.md): the Anthropic chat client.
- [engine/beta-i29p1-diff.md](engine/beta-i29p1-diff.md): what the Issue 29 Page 1 open beta changes in player powers.

## Design

- [design/guides-to-engine.md](design/guides-to-engine.md): turning forum guides into engine knowledge.
- [design/level-up-harness.md](design/level-up-harness.md): the level-up harness proposal.
- [design/seam-brief-template.md](design/seam-brief-template.md): the template for splitting an issue across agents by file ownership.

## Automation and CI

- [automation/commit-message-workflow.md](automation/commit-message-workflow.md): where each commit message goes and which gate checks it.
- [automation/forum-guides-and-patch-notes.md](automation/forum-guides-and-patch-notes.md): capturing forum guides and the patch timeline.
- [automation/github-mcp.md](automation/github-mcp.md): the project-scoped GitHub MCP server.
- [automation/runbooks/git-workflow-checklist.md](automation/runbooks/git-workflow-checklist.md): issue to pull request to merge.
- [automation/runbooks/fix-unsigned-commits-in-pr.md](automation/runbooks/fix-unsigned-commits-in-pr.md): fixing unsigned commits in a pull request.
- [git/heredoc-commit-messages.md](git/heredoc-commit-messages.md): multi-line commit messages.
- [ci/sonar.md](ci/sonar.md): SonarQube Cloud analysis and the rule gate.
- [ci/github-rulesets/README.md](ci/github-rulesets/README.md): the branch and tag rulesets, immutable releases and the security settings.
- [ci/local-checks-validation-checklist.md](ci/local-checks-validation-checklist.md): checking that local checks match CI.

## Standards

- [style-guides/README.md](style-guides/README.md): the style guides.
- [repository-standards/git-standards.md](repository-standards/git-standards.md), [git-branching.md](repository-standards/git-branching.md) and
  [devsecops-workflow.md](repository-standards/devsecops-workflow.md): git, branching and DevSecOps standards.
- [repository-standards/style-guides/markdown-style-guide.md](repository-standards/style-guides/markdown-style-guide.md): Markdown style.
- [repository-standards/style-guides/error-output-style-guide.md](repository-standards/style-guides/error-output-style-guide.md): a pointer to the error-output contract.

## Archive

- [_archive/MERGE_PLAN-2026.md](_archive/MERGE_PLAN-2026.md): the 2026 install-against-repository hash comparison of the MidsReborn data.
