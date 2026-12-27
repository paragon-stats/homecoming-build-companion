# Git Branching Standards

## Purpose

Define consistent branch naming, when branches are created, and how to clean up branches under squash-merge workflows.

## Branch naming

REQUIRE:

- Use issue-based branch naming with a developer-oriented type prefix:
  - `<type>/<number>-<scope>-short-slug`

Guidance:

- `<number>` MUST be the GitHub issue number.
- `<type>` SHOULD match the issue title type (see "Issue titles"). Prefer:
  - `docs`, `chore`, `feat`, `fix`, `refactor`, `test`, `security`
- `<scope>` SHOULD be a short area identifier (kebab-case). Prefer alignment with `area/*` labels.
- `short-slug` SHOULD be a short kebab-case description (3-6 words).
- Keep names stable and predictable. Avoid personal prefixes.

Examples:

- `docs/78-repo-standards-git-branching`
- `chore/83-precommit-bom-hook`

## Issue titles

REQUIRE:

- Use Conventional Commits style issue titles:
  - `type(scope): short summary`

Guidance:

- `type` SHOULD map to the repo's `type/*` labels where applicable:
  - Source of truth for `type/*` definitions: [../../.github/labels.yml](../../.github/labels.yml) (see the `# Types` section)
  - `docs` -> `type/docs`
  - `chore` -> `type/chore`
  - `feat` -> `type/feat`
  - `fix` -> `type/fix`
  - `refactor` -> `type/refactor`
  - `test` -> `type/test`
  - `security` -> `type/security`

- `scope` SHOULD reflect the impacted area (for example: `ci`, `docs`, `docker`, `dotnet`, `security`, `network`, `traefik`).

Examples:

- `docs(repo-standards): define git branching standard`
- `chore(ci): fix auto-labeler false positives`

## Templates

Use the repo templates when creating issues and pull requests:

- Issues (work-package + incident-rca): [../../.github/ISSUE_TEMPLATE/work-package.yml](../../.github/ISSUE_TEMPLATE/work-package.yml)
- Pull requests: [../../.github/pull_request_template.md](../../.github/pull_request_template.md)

PR issue links (`Closes #...` / `Relates to #...`) go in the template's **Linked issues** section.

## When to create a branch

REQUIRE:

- Create a branch only after the issue details have been fetched and the acceptance criteria are understood.

Rationale:

- Prevents creating branches for the wrong issue or outdated requirements.

## Versioning

This repository uses semantic versioning derived from Conventional Commits.
On every push to `main`, `.github/workflows/release.yml` runs four jobs:

1. `release` runs python-semantic-release through `paragon-stats/github-actions/release` and tags the merge commit when a release is due. Without one, the run ends here.
2. `build` checks out the tag and runs `.github/actions/package`, the steps the `binary` check runs on every pull request.
3. `publish` attests `coh-engine.exe` with GitHub's build provenance and creates the GitHub Release with all its files in one command.
4. `notes` replaces the generated release notes with python-semantic-release's, through `paragon-stats/github-actions/release-notes`.

The `release` job reads the commits since the last `vX.Y.Z` tag. The tag it pushes is signed and annotated, and nothing is committed back.

Every release from this workflow carries five files: `coh-engine.exe`, `coh-engine.cdx.json`, `LICENSE`, `THIRD-PARTY-NOTICES.txt` and `SHA256SUMS`, the checksums of the other four.
A published release is never changed: GitHub locks its tag and files, and only its title, its notes and its pre-release and latest marks stay editable.
The settings behind that are in [the ruleset README](../ci/github-rulesets/README.md#lock-releases-and-version-tags).

`coh-engine.cdx.json` is a CycloneDX SBOM of the CLI's
NuGet packages with their exact resolved versions, indirect ones included. Scope `required` marks the packages the program
references; scope `excluded` marks build-time packages: the analyzers, MinVer, and the AOT compiler and linker packages.
The .NET runtime linked into the executable comes from the SDK `global.json` names and appears in the file only as those
excluded compiler packages. Every CI restore is locked to the committed `packages.lock.json` files.

REQUIRE:

- Tags apply to `main` only, after the merge.
- Feature branches carry no version information.
- Version tags are created by the workflow. A tag placed by hand only seeds the series, in the same form.
  It cannot be moved or deleted afterwards, except by [the steps for a tag cut by mistake](../ci/github-rulesets/README.md#lock-releases-and-version-tags).

Guidance:

- Tag format: `v{MAJOR}.{MINOR}.{PATCH}` (e.g., `v0.10.0`).
- A `feat` commit cuts a minor; `fix`, `perf`, `security` and `revert` cut a patch; every
  other type cuts nothing. A breaking-change marker bumps the minor while the major is 0.
- The policy lives in `pyproject.toml` under `[tool.semantic_release]` and is drift-checked
  against the org's `commit-types.txt` in the commitlint workflow.

### Finish a release that failed

The tag is cut before the build, so a later failure leaves a tag with no release, or a release with GitHub's generated notes.

Start a retry only when no other Release run is waiting.
GitHub keeps one waiting run of this workflow and cancels it when another one queues.
If that cancelled the run of a push, run the workflow once more without a tag: `gh workflow run release.yml --ref main`.

1. Open the failed run and choose **Re-run failed jobs**.
2. If that run is gone, or `release` itself fails because its tag has no release, run the workflow by hand with the tag: `gh workflow run release.yml --ref main -f tag=vX.Y.Z`.
3. Check the release: `gh release view vX.Y.Z` lists the five files.

A retry of a complete release checks the attestation of the published `coh-engine.exe`, publishes nothing and writes the notes again.
A retry builds the tag's own code with the tag's own `.github/actions/package`, so a fix to either on `main` does not reach it.
Tags older than `.github/actions/package` cannot be completed this way; `v0.36.2` and earlier releases stay as they are.
When GitHub refuses the tag name because an immutable release used it, that version cannot be completed either.
A run stopped while publishing can leave a draft release, which does not block a retry; delete it on the Releases page.

### Leave a version that cannot be completed

Fix the fault on `main`.
A `fix` or `feat` commit cuts the next version.
A `ci` commit, such as a fix to `.github/actions/package` alone, cuts none.
The failed version then stays unreleased, and its changes ship with the next version that a `feat` or `fix` cuts.

python-semantic-release writes the notes of one version at a time.
The next release's notes therefore leave out the unreleased version's changes, breaking ones included.
Add them by hand once that release's `notes` job has finished, because the job replaces the whole text:

1. List the commits from the last released version to the unreleased one: `git log --no-merges vLAST..vUNRELEASED`.
2. On the Releases page, edit the new release and copy in the changes and every `BREAKING CHANGE:` text. The notes of an immutable release stay editable.
3. Check the result: `gh release view vNEXT`.

### Namespace separation

Branch names use a `type/` prefix (e.g., `docs/301-...`). Tags
use a `v` prefix (e.g., `v0.10.0`). These namespaces do not
collide.

## Local cleanup after merge (squash merges)

This repository assumes squash merges. Squash merges do not preserve merge ancestry in a way that always satisfies git's "fully merged" checks.

REQUIRE:

- Fetch tags and updated main before cleanup:
  - `git fetch origin main --tags`
- Verify the branch contents are present on `origin/main` using a
  diff, not ancestry.
  - If `git diff --name-status origin/main..HEAD` is empty, treat the
    branch as already present in main.
- Delete the local branch after verification.

Guidance:

- If `git branch -d <branch>` refuses deletion due to "not fully merged", treat that as expected under squash merges.
  - Verify with a diff, then use `git branch -D <branch>` if appropriate.

## Remote cleanup

REQUIRE:

- The agent must not run `git push`.
- Remote branch deletion is a user operation.
