# Security policy

homecoming-build-companion is pre-1.0 software.
Only the latest release is supported; a fix ships in a new release, not as a patch to an older one.
Before you run a downloaded `coh-engine.exe`, [check the file](docs/quick-start.md#check-the-file-before-you-run-it).

## Reporting a vulnerability

Report security issues privately through GitHub's
[private vulnerability reporting](https://github.com/paragon-stats/homecoming-build-companion/security/advisories/new)
rather than in a public issue.
We aim to acknowledge a report within a few days.

A report is most useful when it names the command or MCP tool, the input that triggers the problem, and what happens.
Leave out real API keys, account names and paths from your own machine.

## Scope

In scope: the `coh-engine` command line, its MCP server, and the scripts and workflows in this repository.
Out of scope: the game, its servers, and the Mids Reborn program.
`coh-engine.exe` carries data files from Mids Reborn, and how it reads them is in scope.

The rules the code follows are in the [security baseline](docs/style-guides/security.md).
