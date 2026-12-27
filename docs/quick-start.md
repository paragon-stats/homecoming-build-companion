# Quick start: check your build with coh-engine

Download one program, check the downloaded file, and use it to check a Mids Reborn build against the game's rules.
The program is one file: you do not install it, and it does not need .NET.

## Before you start

You need:

- A PC with Windows 11 (x64).
- [PowerShell 7](https://learn.microsoft.com/en-us/powershell/scripting/install/install-powershell-on-windows) or later, for the commands on this page.
  Windows 11 comes with an older version, so install it with `winget install --id Microsoft.PowerShell --source winget`.
- A build saved from Mids Reborn as an `.mbd` file. The program does not read the older `.mxd` files, so open one in Mids Reborn and save it as `.mbd` first.

## Download the program

1. Make a new, empty folder.
2. Open the [latest release](https://github.com/paragon-stats/homecoming-build-companion/releases/latest) and note its name, such as `v1.2.3`.
3. Under **Assets**, download `coh-engine.exe` and `SHA256SUMS` into the new folder. You do not need the other files to run the program.
4. Right-click inside the folder and choose **Open in Terminal**. Type `pwsh` and press Enter to start PowerShell 7.

Run every command on this page in that window.
Do not double-click the program: it prints its answer and closes at once.

## Check the file before you run it

### Check that the download is not damaged

This check needs no account.
Paste this command:

```powershell
if ((Get-Content .\SHA256SUMS) -contains "$((Get-FileHash .\coh-engine.exe).Hash)  coh-engine.exe") { 'MATCH' } else { 'NO MATCH' }
```

- `MATCH`: the file is the one the release lists.
- `NO MATCH`: do not run the file. See [If something goes wrong](#if-something-goes-wrong).

This check finds a damaged download.
It does not show who made the file, because both files come from the same page.

### Check where the file was built

This check needs a GitHub account and the [GitHub CLI](https://cli.github.com/).
If you do not want to set them up, go on to the next section; you then know only that the download is not damaged.

If you do not have the GitHub CLI, install it:

```powershell
winget install --id GitHub.cli --source winget
```

Then close every terminal window, open the folder in Terminal again and type `pwsh`.
A window that was already open does not find the new program.

Sign in once:

```powershell
gh auth login
```

Then check the file:

```powershell
gh attestation verify coh-engine.exe -R paragon-stats/homecoming-build-companion --signer-workflow paragon-stats/homecoming-build-companion/.github/workflows/release.yml --source-ref refs/heads/main
```

If it passes, this repository's release workflow built the file from the `main` branch.
It does not promise that the program has no faults.
If the check ran and the file failed it, do not run the file.
If `gh` is not recognized or asks you to sign in, the check did not run. See [If something goes wrong](#if-something-goes-wrong).

## If Windows shows a warning

The program has no Windows code signature, so [Windows may show "Windows protected your PC"](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/smartscreen-reputation).
The warning can come back with each new version.

- If the file passed the check of [where it was built](#check-where-the-file-was-built), choose **Run anyway**. You may have to choose **More info** first.
- If you skipped that check, you know only that the download is not damaged, not who made the file. Whether you run it is your own decision.
- Smart App Control, or the rules on a managed PC, may block the file with no such choice. This page has no way around that block.

Leave these Windows protections switched on.

## Confirm that it runs

```powershell
.\coh-engine.exe --version
```

It prints `coh-engine` and a version number.
The number must be the release's name without the `v`; a `+` and a commit ID may follow it.
If the number differs, you have a file from another release.

To list every command:

```powershell
.\coh-engine.exe --help
```

## Check your build

Copy your `.mbd` file into the same folder.
Then run this command with your file's name, and keep the quotation marks:

```powershell
.\coh-engine.exe validate "My Build.mbd"
```

A build with nothing to report gives one line:

```text
no violations
```

Otherwise you get one line for each finding.
A test build with too many slots gives these two:

```text
build.json:1:1: error: H-SLOT-001: total added slots (68) exceeds the cap (67)
build.json:1:1: error: H-SLOT-005: by level 13, 13 added slots are placed but only 12 have been granted (a slot cannot be placed before it is earned)
```

Each line starts with `build.json:1:1`, which stands for your build and is not a file on your PC.
After it come `error` or `warning`, the rule's ID and what is wrong.
The [hard game limits](style-guides/build-rules/hard-limits.md) explain the slot, power pick and power pool rules.

After `validate`, `$LASTEXITCODE` is 0 for no errors or warnings, 1 for an error or a file it could not check, and 2 for warnings only or a mistyped command.

## If something goes wrong

- **`NO MATCH`.** Delete both files and download them again into a new, empty folder. If it still says `NO MATCH`, do not run the file.
- **`pwsh` is not recognized.** This window was open before you installed PowerShell 7. Close every terminal window and open the folder in Terminal again.
- **`gh` is not recognized.** The GitHub CLI is not installed, or this window was open before you installed it, so nothing was checked.
  Close every terminal window, open the folder in Terminal again, type `pwsh` and run the check again.
- **`gh` asks you to run `gh auth login`.** You are not signed in, so nothing was checked. Sign in and run the check again.
- **A check keeps failing.** Delete the file and [report it privately](../SECURITY.md#reporting-a-vulnerability).
- **`E164`, "does not exist".** Check the file's name, and that it is in the same folder. An `.mxd` file gives this error too, even when it is there.
- **`E77` or `E78`.** The build names a power (`E77`) or an enhancement (`E78`) that the game database built into the program does not have.
  Download the newest release, or replace the power or enhancement in Mids Reborn.
- **`E230` after a usage line.** The command was mistyped. The message says what to change.

## Next steps

- Fix each finding in Mids Reborn, save the build and run `validate` again.
- Add `--slotting` after the file name to check how well the build uses its slots.
  It can add `warning` lines, and `info` lines that do not change the exit code. The [slotting rules](style-guides/build-rules/slotting.md) explain them.
