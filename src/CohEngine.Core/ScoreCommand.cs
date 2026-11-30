using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Nodes;

using CohEngine.Core.Diagnostics;
using CohEngine.Core.Registry;

namespace CohEngine.Core;

/// <summary>The <c>score</c> command: the scoring metrics of a build dump, as JSON in the shape the MCP <c>score</c> tool answers with.</summary>
/// <param name="BuildDirectory">The build's Mids dump directory.</param>
/// <param name="MidsDirectory">The shared-dump directory, or null for the build directory's grandparent.</param>
/// <param name="AttribModPath"><c>AttribMod.json</c>, or null for the default.</param>
/// <param name="MathsPath"><c>Maths.mhd</c>, or null for the default.</param>
internal sealed record ScoreCommand(string BuildDirectory, string? MidsDirectory, string? AttribModPath, string? MathsPath)
{
    private const string MidsDirOption = "--mids-dir";

    private const string AttribModOption = "--attribmod";

    private const string MathsOption = "--maths";

    private static readonly string[] Options = [MidsDirOption, AttribModOption, MathsOption];

    /// <summary>Parses the arguments after <c>score</c>.</summary>
    /// <param name="args">The arguments after the command name.</param>
    /// <param name="parsed">The command, when parsing succeeded.</param>
    /// <param name="problem">The reason, when parsing failed.</param>
    /// <returns>True when the arguments parsed.</returns>
    public static bool TryParse(IReadOnlyList<string> args, [NotNullWhen(true)] out ScoreCommand? parsed, out string problem)
    {
        string? build = null;
        Dictionary<string, string> options = new(StringComparer.Ordinal);
        parsed = null;
        problem = string.Empty;
        for (int index = 0; index < args.Count; index++)
        {
            string arg = args[index];
            if (Options.Contains(arg.Split('=')[0], StringComparer.Ordinal))
            {
                if (!ValidateArguments.TryTakeValue(args, ref index, out string name, out string value))
                {
                    problem = UsageError.MissingValue(name);
                    return false;
                }

                options[name] = value;
            }
            else if (arg.StartsWith('-') || build is not null)
            {
                problem = UsageError.Unrecognized(arg, Options);
                return false;
            }
            else
            {
                build = arg;
            }
        }

        if (build is null)
        {
            problem = UsageError.Required("build_dir", "give the build's Mids dump directory");
            return false;
        }

        parsed = new ScoreCommand(build, options.GetValueOrDefault(MidsDirOption), options.GetValueOrDefault(AttribModOption), options.GetValueOrDefault(MathsOption));
        return true;
    }

    /// <summary>Computes the build's metrics.</summary>
    /// <returns>The JSON text.</returns>
    /// <exception cref="EngineException">The build is a <c>.mbd</c> file, or a named path does not exist.</exception>
    public string Run()
    {
        BuildPaths.RequireDump(BuildDirectory, "build_dir");
        string mids = BuildPaths.MidsDirectory(MidsDirectory, BuildDirectory, MidsDirOption);
        BuildPaths.RequireFile(AttribModPath, AttribModOption);
        BuildPaths.RequireFile(MathsPath, MathsOption);
        ComputedBuild build = DumpScoring.Compute(BuildDirectory, mids, AttribModPath, MathsPath);
        return new JsonObject
        {
            ["data_version"] = DataVersion.Of(mids, BuildDirectory, DumpScoring.AttribModPath(mids, AttribModPath), DumpScoring.MathsPath(mids, MathsPath)),
            ["class_name"] = build.ClassName,
            ["metrics"] = new JsonArray([.. build.Metrics.Select(MetricJson)]),
        }.ToJsonString();
    }

    private static JsonNode MetricJson(MetricReading metric)
    {
        JsonObject view = new() { ["name"] = metric.Name };
        view[metric.Value.IsFlag ? "flag" : "number"] = metric.Value.IsFlag ? metric.Value.IsTrue : metric.Value.Number;
        return view;
    }
}
