# GitHub rulesets

`main-ruleset.json` is the request body for the `main` branch ruleset (id 15875338), and `tag-ruleset.json` the one for the version tags.
The repository admin applies it by hand; nothing in CI changes repository settings.

## What the `main` ruleset enforces

- No deletion of `main` and no non-fast-forward pushes.
- Signed commits.
- Pull requests only, merge commits only, with one approving review, code-owner review (see `.github/CODEOWNERS`), resolved review threads and stale-review dismissal on push.
- Required status checks, with branches up to date before merge.
- Code quality findings at the `warnings` severity.
- CodeQL alerts block a pull request (see "Code-scanning merge gate" below).

## Bypass

The one bypass actor is the repository operator (user id 35460307) in `pull_request` mode.
The operator can merge their own pull request without a second reviewer.
Direct pushes to `main` stay blocked, and each bypass is recorded in the repository audit log.
Nobody else can bypass.

## Apply the ruleset

```bash
gh api -X PUT repos/paragon-stats/homecoming-build-companion/rulesets/15875338 --input docs/ci/github-rulesets/main-ruleset.json
```

Verify:

```bash
gh api repos/paragon-stats/homecoming-build-companion/rulesets/15875338 --jq '.bypass_actors, (.rules[]|select(.type=="pull_request").parameters)'
```

Expect `required_approving_review_count` 1, `require_code_owner_review` true, and exactly one bypass actor in `pull_request` mode.

Requiring a check that has never reported freezes every pull request.
So a change to the required check list is applied on GitHub before the pull request that needs it merges, and only once every new check has reported on a pull request.

## Required check names

Each required check is reported by exactly one job, on `pull_request` and on `merge_group`.
`RequiredCheckTests` in `tests/CohEngine.Analyzers.Tests/Ci` reads the rulesets and the workflows and fails when that stops being true.

`main-ruleset.json` requires the jobs' own checks, so no workflow has to post a status:

| Check | Workflow / job |
| --- | --- |
| `lint` | `super-linter.yml` / `lint` |
| `commitlint` | `commitlint.yml` / `commitlint` |
| `pr-title` | `commitlint.yml` / `pr-title` |
| `release-policy` | `commitlint.yml` / `release-policy` |
| `build (windows-latest)` | `build.yml` / `build` |
| `binary` | `build.yml` / `binary` |
| `analyze (csharp)` | `codeql.yml` / `analyze` |
| `sonar` | `sonar.yml` / `sonar` |

A job skipped by its `if:` still reports its check as skipped, which satisfies the ruleset, so `commitlint` and `pr-title` need nothing extra in the merge queue.
No workflow posts a commit status: the checks are the jobs' own.

## Lock releases and version tags

Two settings keep a published version as it was published:

- **Immutable releases** lock a release's files and its tag when it is published.
  The setting covers only releases published while it is on, so switch it on before the first release that carries `coh-engine.exe`.
- **The tag ruleset** stops anyone, the operator included, from moving or deleting a `v*` tag.
  It covers a tag before its release is published, and the tags of older releases.
  It has no `creation` rule, because that would also refuse the tag the release workflow pushes.

```bash
gh api -X PUT repos/paragon-stats/homecoming-build-companion/immutable-releases
gh api -X POST repos/paragon-stats/homecoming-build-companion/rulesets --input docs/ci/github-rulesets/tag-ruleset.json
```

Verify:

```bash
gh api repos/paragon-stats/homecoming-build-companion/immutable-releases --jq .enabled
gh api "repos/paragon-stats/homecoming-build-companion/rulesets?targets=tag" --jq '.[] | [.id, .name, .enforcement]'
```

Expect `true`, then one line with the ruleset's id, `version tags` and `active`.
The release workflow's last step fails when the release it published is not immutable.

Leave python-semantic-release's `add_partial_tags` off: it moves a `v1` and a `v1.2` tag at every release, which the ruleset refuses.

To remove a tag cut by mistake, before its release is published:

1. On the repository's **Settings** > **Rules** > **Rulesets** page, set `version tags` to **Disabled**.
2. Delete the tag: `git push origin :refs/tags/vX.Y.Z`.
3. Put the committed ruleset back with the id from the verify command, then run that command again:

   ```bash
   gh api -X PUT repos/paragon-stats/homecoming-build-companion/rulesets/<id> --input docs/ci/github-rulesets/tag-ruleset.json
   ```

Once the release is published, leave the tag and cut a new version.

## Enable secret scanning

Secret scanning, non-provider patterns and push protection are free on public repositories.
If the PATCH is refused because non-provider patterns is unavailable on this plan, run the same command with `--input docs/ci/github-rulesets/security-and-analysis.fallback.json`.
That body enables `secret_scanning` and `secret_scanning_push_protection` only.

```bash
gh api -X PATCH repos/paragon-stats/homecoming-build-companion --input docs/ci/github-rulesets/security-and-analysis.json
```

Verify:

```bash
gh api repos/paragon-stats/homecoming-build-companion --jq .security_and_analysis
```

To roll back, run the same command with each status set to `disabled`.

## Code-scanning merge gate

`main-ruleset.json` carries a `code_scanning` rule for the `CodeQL` tool (alerts threshold `all`, security alerts threshold `all`).
The rule is permanent.
On 2026-11-10 it was applied to ruleset 15875338 while `main` had 414 open alerts.
Pull request #149, which had no open alerts of its own, showed code scanning as satisfied and merged.
So the rule judges only the alerts a pull request introduces, not the backlog on the base branch.
GitHub's documentation does not say this, which is why it is recorded here.
The pages checked are the [REST rules reference][rest-rules], [available rules for rulesets][available-rules] and [set merge protection][merge-protection].

- Apply: run the command under "Apply the ruleset".
- Dismiss a deliberate alert: open it on the Security tab under Code scanning, choose Dismiss alert, pick a reason and write a comment that says why.
  The one exact float comparison in `src/CohEngine.Core/Maths/Exact.cs` is an example.
- Remove the rule, if ever needed: `main-ruleset.rollback.json` is the ruleset as it was before the rule, and this command restores it.

```bash
gh api -X PUT repos/paragon-stats/homecoming-build-companion/rulesets/15875338 --input docs/ci/github-rulesets/main-ruleset.rollback.json
```

[rest-rules]: https://docs.github.com/en/rest/repos/rules
[available-rules]: https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-rulesets/available-rules-for-rulesets
[merge-protection]: https://docs.github.com/en/code-security/how-tos/find-and-fix-code-vulnerabilities/manage-your-configuration/set-merge-protection
