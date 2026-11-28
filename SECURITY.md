# Security policy

homecoming-build-companion is pre-1.0 software.
Only the latest release is supported; a fix ships in a new release, not as a patch to an older one.

## Reporting a vulnerability

Report security issues privately through GitHub's
[private vulnerability reporting](https://github.com/paragon-stats/homecoming-build-companion/security/advisories/new)
rather than in a public issue.
We aim to acknowledge a report within a few days.

A report is most useful when it names the command or MCP tool, the input that triggers the problem, and what happens.
Leave out real API keys, account names and paths from your own machine.

## Scope

In scope: the `coh-engine` command line, its MCP server, and the scripts and workflows in this repository.
Out of scope: the game, its servers, and Mids Reborn, which this project reads but does not ship.

The rules the code follows are in the [security baseline](docs/style-guides/security.md).
