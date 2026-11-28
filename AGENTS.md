# Commands to run before a change is done

The rules live in [CONTRIBUTING.md](CONTRIBUTING.md) and the [style guides](docs/style-guides/README.md).
This file lists only the commands that check them, as [the AI-assistance policy](docs/style-guides/ai-assistance-policy.md) allows.

## Once per clone

```text
make bootstrap
make hooks-check
```

## Build and test

```text
dotnet build
dotnet test
dotnet format --verify-no-changes --severity error
```

The build treats every warning as an error; `make dotnet-build` runs `dotnet build -warnaserror`.

## Checks the hooks run

```text
dotnet run scripts/dev/check-text-files.cs -- --files <paths>
dotnet run scripts/dev/check-encoding.cs -- --staged
dotnet run scripts/dev/check-coverage-exclusions.cs -- --staged
dotnet run scripts/dev/check-banned-words.cs
dotnet run scripts/dev/check-git-signing.cs
```

Run a whole hook group by hand:

```text
dotnet husky run --group pre-commit
dotnet husky run --group pre-push
```

## Lint and the published binary

```text
make super-linter
make dotnet-publish
src/CohEngine.Cli/bin/Release/net10.0/win-x64/publish/CohEngine.Cli.exe --version
src/CohEngine.Cli/bin/Release/net10.0/win-x64/publish/CohEngine.Cli.exe --help
```

`make super-linter` needs Docker.
