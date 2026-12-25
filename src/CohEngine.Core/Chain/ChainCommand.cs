using System.Globalization;

using CohEngine.Core.Diagnostics;
using CohEngine.Core.Registry;

namespace CohEngine.Core.Chain;

/// <summary>The <c>chain</c> subcommand: argument parsing, the error contract, and the report output.</summary>
public static class ChainCommand
{
    private const string Usage = "usage: coh-engine chain build_dir [--mids-dir DIR] [--clicksoff-dir DIR] [--canonical DIR] [--mids-db DIR] "
        + "[--stance {melee,ranged,hybrid,all}] [--form FORM] [--target TARGET] [--move {run,jump,fly}] [--standoff FT] "
        + "[--assume KEY=VALUE] [--format {text,json}]";

    private static readonly string[] OptionNames = ["--mids-dir", "--clicksoff-dir", "--canonical", "--mids-db", "--stance", "--form", "--target", "--move", "--standoff", "--assume", "--format"];

    /// <summary>Runs the subcommand.</summary>
    /// <param name="args">The arguments after <c>chain</c>.</param>
    /// <param name="output">Where the report goes.</param>
    /// <param name="error">Where errors go.</param>
    /// <param name="workingDirectory">The directory relative paths resolve against, or null for the process's.</param>
    /// <returns>0 for no findings above info, 1 on an input error or an error finding, 2 for a warning, 2 for a usage error.</returns>
    public static int Run(IReadOnlyList<string> args, TextWriter output, TextWriter error, string? workingDirectory = null)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);
        if (UsageError.IsHelp(args))
        {
            output.Write(Usage + "\n");
            return 0;
        }

        Options? options = Parse(args, error);
        if (options is null)
        {
            return UsageError.ExitCode;
        }

        try
        {
            return Execute(options, output, workingDirectory);
        }
        catch (Exception failure) when (InputErrors.Handles(failure))
        {
            error.Write($"error: {InputErrors.Message(failure)}\n");
            return 1;
        }
    }

    private static int Execute(Options options, TextWriter output, string? workingDirectory)
    {
        string display = ChainPaths.Norm(options.BuildDir);
        string Resolve(string path)
        {
            string normal = ChainPaths.Norm(path);
            return workingDirectory is null || Path.IsPathRooted(normal) ? normal : Path.Join(workingDirectory, normal);
        }

        // The checks see each path as the user typed it, so their messages echo it; the planner gets it normalised.
        string Given(string path)
        {
            return workingDirectory is null || Path.IsPathRooted(path) ? path : Path.Join(workingDirectory, path);
        }

        BuildPaths.RequireDump(Given(options.BuildDir), "build_dir");
        if (options.MidsDb is not null)
        {
            BuildPaths.RequireDirectory(Given(options.MidsDb), "--mids-db");
        }

        string mids = BuildPaths.MidsDirectory(options.MidsDir is not null ? Given(options.MidsDir) : null, Given(options.BuildDir), "--mids-dir");
        ChainRequest request = new()
        {
            BuildDir = Resolve(display),
            MidsDir = options.MidsDir is not null ? Resolve(options.MidsDir) : mids,
            ClicksOffDir = options.ClicksOffDir is not null ? Resolve(options.ClicksOffDir) : null,
            Canonical = options.Canonical is not null ? Resolve(options.Canonical) : null,
            MidsDb = options.MidsDb is not null ? Resolve(options.MidsDb) : null,
            Scenario = ChainReport.ParseTarget(options.Target),
            Move = options.Move,
            StandoffFt = options.Standoff,
            Assumptions = ChainReport.ParseAssumptions(options.Assume),
        };
        ChainRun run = ChainRun.Plan(request, options.Stance, options.Form, display);
        output.Write((string.Equals(options.Format, "json", StringComparison.Ordinal) ? run.Json() : run.Text()) + "\n");
        return run.ExitCode;
    }

    private static Options? Parse(IReadOnlyList<string> args, TextWriter error)
    {
        Options options = new();
        List<string> assume = [];
        string? build = null;
        int i = 0;
        while (i < args.Count)
        {
            (string token, string? inline) = SplitInline(args[i++]);
            if (!token.StartsWith("--", StringComparison.Ordinal))
            {
                if (build is not null)
                {
                    return Refuse(error, UsageError.Unrecognized(token, OptionNames));
                }

                build = token;
                continue;
            }

            string? value = inline ?? NextArgument(args, i);
            if (value is null)
            {
                return Refuse(error, UsageError.MissingValue(token));
            }

            if (inline is null)
            {
                i++;
            }

            string? problem = Apply(options, assume, token, value);
            if (problem is not null)
            {
                return Refuse(error, problem);
            }
        }

        if (build is null)
        {
            return Refuse(error, UsageError.Required("build_dir", "give the build's Mids dump directory"));
        }

        return options with { BuildDir = build, Assume = assume };
    }

    /// <summary>An option written as <c>--name=value</c> split into name and value; any other token has no inline value.</summary>
    private static (string Token, string? Inline) SplitInline(string token)
    {
        if (token.StartsWith("--", StringComparison.Ordinal) && token.Contains('=', StringComparison.Ordinal))
        {
            int equals = token.IndexOf('=', StringComparison.Ordinal);
            return (token[..equals], token[(equals + 1)..]);
        }

        return (token, null);
    }

    private static string? NextArgument(IReadOnlyList<string> args, int index)
    {
        return index < args.Count ? args[index] : null;
    }

    private static string? Apply(Options options, List<string> assume, string name, string value)
    {
        switch (name)
        {
            case "--mids-dir":
                options.MidsDir = value;
                return null;
            case "--clicksoff-dir":
                options.ClicksOffDir = value;
                return null;
            case "--canonical":
                options.Canonical = value;
                return null;
            case "--mids-db":
                options.MidsDb = value;
                return null;
            case "--form":
                options.Form = value;
                return null;
            case "--target":
                options.Target = value;
                return null;
            case "--assume":
                assume.Add(value);
                return null;
            case "--stance":
                options.Stance = value;
                return ChainRun.StanceChoices.Contains(value, StringComparer.Ordinal) ? null : UsageError.InvalidChoice(name, value, ChainRun.StanceChoices);
            case "--move":
                options.Move = value;
                return ChainReport.Moves.Contains(value, StringComparer.Ordinal) ? null : UsageError.InvalidChoice(name, value, ChainReport.Moves);
            case "--format":
                options.Format = value;
                return value is "text" or "json" ? null : UsageError.InvalidChoice(name, value, ["text", "json"]);
            case "--standoff":
                if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double feet))
                {
                    return UsageError.NotANumber(name, value, "standoff in feet");
                }

                options.Standoff = feet;
                return null;
            default:
                return UsageError.Unrecognized(name, OptionNames);
        }
    }

    private static Options? Refuse(TextWriter error, string message)
    {
        error.Write(UsageError.Text(Usage, "coh-engine chain", message));
        return null;
    }

    private sealed record Options
    {
        public string BuildDir { get; init; } = string.Empty;

        public string? MidsDir { get; set; }

        public string? ClicksOffDir { get; set; }

        public string? Canonical { get; set; }

        public string? MidsDb { get; set; }

        public string Stance { get; set; } = "all";

        public string? Form { get; set; }

        public string Target { get; set; } = "single";

        public string Move { get; set; } = "run";

        public double? Standoff { get; set; }

        public IReadOnlyList<string> Assume { get; init; } = [];

        public string Format { get; set; } = "text";
    }
}
