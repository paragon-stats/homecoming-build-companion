using CohEngine.Core.Chain;
using CohEngine.Core.Data;
using CohEngine.Core.Diagnostics;
using CohEngine.Core.PatchNotes;
using CohEngine.Core.Registry;
using CohEngine.Core.SourceMaterial;

namespace CohEngine.Core;

/// <summary>
/// The CLI's whole behavior, in Core so it is testable and coverage-measured;
/// Program.cs stays a one-line shim.
/// </summary>
public static class CliRunner
{
    private const string Usage = "usage: coh-engine [--version | --help | rules | mcp | chain BUILD_DIR [options] | score BUILD_DIR [--mids-dir DIR] [--attribmod PATH] [--maths PATH] | ask --build BUILD --model NAME [--mids-dir DIR] [--provider anthropic|openai|mistral|local] [--base-url URL] [--api-key-env NAME] [--] <question> | extract-canonical [--zip ZIP] [--out-dir DIR] [--force] | patch-notes [--out DIR] [--source NAME]... [--delay S] [--user-agent UA] [--canonical DIR] [--cache DIR] [--reparse] | source-manifest [--source-root PATH] [--out FILE] | validate <build> [--mids-dir DIR] [--format text|json] [--slotting] [--expect NAME=VALUE]...] (a claim holds when the number, rounded half away from zero to the claim's own decimal places, equals it); coh-engine <command> --help prints one command's usage";

    private const string RulesUsage = "usage: coh-engine rules";

    private const string ValidateUsage = "usage: coh-engine validate <build> [--mids-dir DIR] [--format text|json] [--slotting] [--expect NAME=VALUE]... (a claim holds when the number, rounded half away from zero to the claim's own decimal places, equals it)";

    private const string ScoreUsage = "usage: coh-engine score BUILD_DIR [--mids-dir DIR] [--attribmod PATH] [--maths PATH]";

    private static readonly string[] Commands = ["rules", "validate", "chain", "score", "extract-canonical", "patch-notes", "source-manifest", "mcp", "ask"];

    /// <summary>Runs the CLI and returns the process exit code.</summary>
    /// <param name="args">The command-line arguments.</param>
    /// <param name="output">Where normal output goes.</param>
    /// <param name="error">Where usage errors go.</param>
    /// <param name="mbdSource">Resolves a <c>.mbd</c> file for <c>validate</c>; null reports the <c>.mbd</c> form as unavailable.</param>
    /// <returns>The exit code: for <c>validate</c>, 1 on an error finding or bad input, 2 on warnings only; 2 on an unrecognised command line.</returns>
    public static int Run(string[] args, TextWriter output, TextWriter error, IMbdBuildSource? mbdSource = null)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);
        CommandOutput.UseLf(output, error);

        switch (args)
        {
            case []:
                output.WriteLine("coh-engine: the build engine for City of Heroes: Homecoming, with the build math of MidsReborn.");
                output.WriteLine("Commands: rules, validate, chain, score, extract-canonical, patch-notes, source-manifest, mcp, ask. Run coh-engine --help for the usage.");
                return 0;
            case ["--version"]:
                output.WriteLine("coh-engine " + EngineInfo.Version);
                return 0;
            case ["--help"] or ["-h"]:
                output.WriteLine(Usage);
                return 0;
            case ["rules"]:
                PrintRules(output);
                return 0;
            case [{ } command, _] when UsageError.IsHelp(args[1..]) && OwnUsage(command) is { } usage:
                output.WriteLine(usage);
                return 0;
            case ["chain", ..]:
                return ChainCommand.Run(args[1..], output, error);
            case ["extract-canonical", ..]:
                return CanonicalExtractCommand.Run(args[1..], output, error);
            case ["validate", ..]:
                return RunValidate(args, output, error, mbdSource);
            case ["score", ..]:
                return RunScore(args, output, error);
            case ["patch-notes", ..]:
                return Guarded(() => PatchNotesCommand.Run(args[1..], output, error, handler: null), error);
            case ["source-manifest", ..]:
                return Guarded(() => SourceManifest.Run(args[1..], output, error, Environment.GetEnvironmentVariable, () => SourceRoot.GitUserName(Directory.GetCurrentDirectory())), error);
            default:
                error.Write(UsageError.Text(Usage, "coh-engine", $"unrecognized arguments: {string.Join(' ', args)}; run one of the commands {string.Join(", ", Commands)}, or coh-engine --help"));
                return UsageError.ExitCode;
        }
    }

    /// <summary>The usage line of a command whose command line <see cref="CliRunner"/> parses itself; the other commands print their own.</summary>
    private static string? OwnUsage(string command)
    {
        return command switch
        {
            "rules" => RulesUsage,
            "validate" => ValidateUsage,
            "score" => ScoreUsage,
            _ => null,
        };
    }

    /// <summary>Lists the registries under their headings, in registry order.</summary>
    private static void PrintRules(TextWriter output)
    {
        (string Heading, IReadOnlyList<RuleInfo> Rules)[] sections =
        [
            ("legality rules:", RuleRegistry.Legality()),
            ("hard-limit rules:", RuleRegistry.HardLimits()),
            ("enhancement aspect handlers:", RuleRegistry.EnhancementAspects),
            ("scoring metrics:", RuleRegistry.Metrics()),
        ];
        foreach ((string heading, IReadOnlyList<RuleInfo> rules) in sections)
        {
            output.WriteLine(heading);
            foreach (RuleInfo rule in rules)
            {
                output.WriteLine("  " + rule.Id);
            }
        }
    }

    private static int RunValidate(string[] args, TextWriter output, TextWriter error, IMbdBuildSource? mbdSource)
    {
        if (!ValidateArguments.TryParse(args[1..], out ValidateArguments? parsed, out string problem))
        {
            error.Write(UsageError.Text(ValidateUsage, "coh-engine validate", problem));
            return UsageError.ExitCode;
        }

        return Guarded(
            () =>
            {
                BuildPaths.RequireBuild(parsed.BuildPath, "build_dir");
                IReadOnlyList<Diagnostic> diagnostics = [.. Validate(parsed, mbdSource), .. Verify(parsed)];
                output.WriteLine(ValidationText(parsed.Json, diagnostics));
                return DiagnosticFormatter.ExitCode(diagnostics);
            },
            error);
    }

    private static int RunScore(string[] args, TextWriter output, TextWriter error)
    {
        if (!ScoreCommand.TryParse(args[1..], out ScoreCommand? parsed, out string problem))
        {
            error.Write(UsageError.Text(ScoreUsage, "coh-engine score", problem));
            return UsageError.ExitCode;
        }

        return Guarded(
            () =>
            {
                output.WriteLine(parsed.Run());
                return 0;
            },
            error);
    }

    private static string ValidationText(bool json, IReadOnlyList<Diagnostic> diagnostics)
    {
        if (json)
        {
            return DiagnosticFormatter.FormatJson(diagnostics);
        }

        return diagnostics.Count > 0 ? DiagnosticFormatter.FormatText(diagnostics) : "no violations";
    }

    private static IReadOnlyList<Diagnostic> Validate(ValidateArguments parsed, IMbdBuildSource? mbdSource)
    {
        if (!BuildPaths.IsMbd(parsed.BuildPath))
        {
            return ValidateCommand.RunDump(parsed.BuildPath, MidsOf(parsed), ChecksOf(parsed));
        }

        return mbdSource is null
            ? throw new EngineException($"{ErrorCodes.E72}: cannot read {parsed.BuildPath}: .mbd validation is not available in this build; validate a Mids dump directory instead")
            : ValidateCommand.RunMbd(mbdSource, parsed.BuildPath, BuildPaths.MbdSharedFileSet(parsed.MidsDirectory, "--mids-dir"), ChecksOf(parsed));
    }

    /// <summary>The shared dump directory of a dump directory: <c>--mids-dir</c>, or two levels above the build, checked by <see cref="BuildPaths.ValidationMidsDirectory"/>.</summary>
    private static string MidsOf(ValidateArguments parsed)
    {
        return BuildPaths.ValidationMidsDirectory(parsed.MidsDirectory, parsed.BuildPath, "--mids-dir");
    }

    private static ValidateChecks ChecksOf(ValidateArguments parsed)
    {
        return parsed.Slotting ? ValidateChecks.All | ValidateChecks.Slotting : ValidateChecks.All;
    }

    /// <summary>The <c>--expect</c> claims checked against the build's computed metrics; nothing is computed when none were given.</summary>
    private static IReadOnlyList<Diagnostic> Verify(ValidateArguments parsed)
    {
        if (parsed.Expectations.Count == 0)
        {
            return [];
        }

        if (BuildPaths.IsMbd(parsed.BuildPath))
        {
            throw new EngineException($"{ErrorCodes.E163}: cannot compute metrics for {parsed.BuildPath}: --expect needs a Mids dump directory, not a .mbd file, because a .mbd holds no power effects; validate a dump directory instead");
        }

        string mids = MidsOf(parsed);
        return Expectations.Verify(parsed.Expectations, DumpScoring.Compute(parsed.BuildPath, mids), TotalsData.LoadEnumMaps(Path.Join(mids, "enums.json")), parsed.BuildPath);
    }

    /// <summary>Runs a subcommand; an input error prints one <c>error:</c> line on stderr, worded by <see cref="InputErrors"/>, and exits 1, with no stack trace.</summary>
    private static int Guarded(Func<int> run, TextWriter error)
    {
        try
        {
            return run();
        }
        catch (Exception exception) when (InputErrors.Handles(exception))
        {
            error.WriteLine("error: " + InputErrors.Message(exception));
            return 1;
        }
    }
}
