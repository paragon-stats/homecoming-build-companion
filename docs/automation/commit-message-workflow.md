# Commit message workflow

Every message written during development feeds something downstream: a version bump, a
changelog entry, an issue closure, or the permanent history on `main`. This document maps
which message goes where, which gate protects it, and why each gate exists.

The rules themselves live in [`docs/repository-standards/git-standards.md`](../repository-standards/git-standards.md); this
is the mechanical picture behind them.

## The pipeline

```mermaid
flowchart TD
    subgraph Authoring
        CM[Commit message<br/>type scope subject]
        PT[Pull request title]
        PB[Pull request body]
    end

    subgraph Gates
        CL[commitlint job<br/>lints each PR commit]
        PL[pr-title job<br/>lints the PR title]
    end

    subgraph Merge
        MC[Merge commit<br/>subject from PR title<br/>body from PR body]
        HIST[Individual commits<br/>preserved verbatim]
    end

    subgraph Consumers
        VER[Version bump]
        CHG[Changelog and release notes]
        ISS[Issue auto-close]
    end

    CM --> CL --> HIST
    PT --> PL --> MC
    PB --> MC
    HIST --> VER
    HIST --> CHG
    HIST --> ISS
    PB --> ISS
```

## Which gate covers what

| Message | Gate | Trigger | Why it matters |
| --- | --- | --- | --- |
| Each commit on a PR | `commitlint` | `pull_request` | Type drives the version bump and the changelog group |
| PR title | `pr-title` | `pull_request` including `edited` | Becomes the merge commit subject on `main` |

Both run the same validator, the org's `check-commit-message.sh` vendored in `scripts/git/`, so they
cannot disagree about what a valid message is.

## Why the title is gated

**The PR title was load-bearing and ungated.** The repository sets
`merge_commit_title = PR_TITLE`, so the title becomes the subject of the merge commit that
lands on `main`. The changelog generator and the version bump both read that subject. Until
the `pr-title` job existed, nothing validated it — a mistyped title put a non-conventional
commit on `main` with no gate anywhere in the pipeline. The job includes the `edited` trigger
because a title can be changed after the PR opens, long after the last commit was pushed.

The merge commit is not linted on its own. Its subject is the PR title, which `pr-title`
lints, and merge commits whose subject begins with the word `Merge` are exempt inside the
validator, so the title gate covers it whichever way `merge_commit_title` is configured.
Direct pushes to `main` are blocked by the ruleset's pull-request rule.

## Where the version comes from

```mermaid
flowchart LR
    A[Commits since the last tag] --> B{Highest type present}
    B -->|breaking marker| C[Major<br/>currently minor while below 1.0.0]
    B -->|feat| D[Minor]
    B -->|fix perf security revert| E[Patch]
    B -->|docs test ci chore style refactor| F[No release]
    C --> G[New tag]
    D --> G
    E --> G
    F --> H[No tag cut]
    G --> I[Build, attest and publish the GitHub Release]
    I --> J[Release notes from the commits]
```

The bump is computed from the commits since the most recent tag, not from the PR as a unit.
Because a release is cut on every merge to `main`, that range is exactly one PR's commits, so
in practice each PR produces one version. Skipping a release for a no-release merge means the
next release covers more than one PR and they collapse into a single bump.

The mapping is declared in `pyproject.toml` under `[tool.semantic_release.commit_parser_options]`
and restates `commit-types.txt` (vendored from `paragon-stats/github-actions` into `scripts/git/`), the org's source of truth for
commit types and their release levels. The commitlint workflow fails a pull request when the two drift.

## Version history

Tags `v0.1.0` through `v0.8.0` were backfilled onto `main` to reconstruct the version history
from the merge record, one bump per merged pull request in chronological order. They are
annotated and SSH-signed. Before that backfill no tags existed, which meant a changelog
generator had no release boundary to work from and no baseline to bump from.

The project deliberately stays below 1.0.0 until the last step of the [roadmap](../ROADMAP.md).
A breaking change marker is still written on breaking commits, but below 1.0.0 it produces a minor bump
rather than a major one, which is semver's own guidance for the 0.x series.

## What the platform enforces

The controls live in the repository rulesets on GitHub, not in any release tool. The ruleset on the
default branch is active, with [one bypass actor](../ci/github-rulesets/README.md#bypass), and enforces:

| Rule | Effect |
| --- | --- |
| `required_signatures` | Every commit reaching the default branch must be signed |
| `pull_request` | No direct pushes; merges restricted to the merge-commit method |
| `required_status_checks` | The checks below must pass, and the branch must be current |
| `deletion`, `non_fast_forward` | The branch cannot be deleted or force-pushed |
| `code_quality` | Code-quality gate |

Required status checks: `lint`, `commitlint`, `pr-title`, `release-policy`, `build (windows-latest)`, `binary`, `analyze (csharp)` and `sonar` (see [the ruleset README](../ci/github-rulesets/README.md)).

A second ruleset stops version tags from being moved or deleted, and GitHub locks each published release
(see [Lock releases and version tags](../ci/github-rulesets/README.md#lock-releases-and-version-tags)).

`required_linear_history` was deliberately removed. It forbids merge commits, and merge commits
are the only merge method that preserves both per-commit messages and their signatures — squash
discards the messages, and GitHub cannot sign the commits it recreates during a rebase merge, so
rebase and `required_signatures` are mutually exclusive. Dropping linear history was the only
change that satisfies both goals; signature enforcement is untouched.

## Known gaps

- **No rule checks a tag's signature.** The release workflow signs each tag, but the rulesets govern
  commit signatures on the branch, and who may move or delete a tag, not signatures on tag objects.
- **Merge commits can be double-counted.** With `merge_commit_title = PR_TITLE` the merge
  commit is itself conventional, so a changelog generator sees both it and the commits it
  merges. Setting the title back to the default merge message makes it unconventional, and it
  is then filtered out automatically.

## Reference

- [`docs/repository-standards/git-standards.md`](../repository-standards/git-standards.md) — the binding conventions.
- [`scripts/git/check-commit-message.sh`](../../scripts/git/check-commit-message.sh) — the single validator the hook and both gates call; never edit the vendored copy.
- [`.github/workflows/commitlint.yml`](../../.github/workflows/commitlint.yml) — the three gates.
- [`pyproject.toml`](../../pyproject.toml) `[tool.semantic_release]` — the bump rules the release workflow applies.
- [`scripts/ci/check-release-policy.cs`](../../scripts/ci/check-release-policy.cs) — the drift check against `commit-types.txt`.
