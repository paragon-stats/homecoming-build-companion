using System.Diagnostics.CodeAnalysis;

using CohEngine.Ai;
using CohEngine.Core.Diagnostics;

namespace CohEngine.Cli.Ask;

/// <summary>The parsed <c>ask</c> command line.</summary>
/// <param name="Question">The question to answer.</param>
/// <param name="BuildPath">The Mids dump directory or <c>.mbd</c> file.</param>
/// <param name="Provider">The wire protocol.</param>
/// <param name="Preset">The server defaults for the OpenAI-compatible protocol.</param>
/// <param name="Model">The model name.</param>
/// <param name="BaseUrl">Replaces the provider's base URL, or null.</param>
/// <param name="ApiKeyEnvironmentVariable">Replaces the provider's key variable, or null; never the key itself.</param>
/// <param name="MidsDirectory">The shared dump directory, or null for two levels above the build, as for <c>validate</c>.</param>
internal sealed record AskArguments(string Question, string BuildPath, ChatProvider Provider, ChatPreset Preset, string Model, string? BaseUrl, string? ApiKeyEnvironmentVariable, string? MidsDirectory)
{
    private const string BuildOption = "--build";

    private const string ModelOption = "--model";

    private static readonly string[] Options = [BuildOption, "--mids-dir", "--provider", ModelOption, "--base-url", "--api-key-env"];

    /// <summary>Parses the arguments after <c>ask</c>, accepting <c>--opt value</c> and <c>--opt=value</c>, and <c>--</c> before a question that starts with a dash.</summary>
    /// <param name="args">The arguments after the command name.</param>
    /// <param name="parsed">The parsed arguments, when parsing succeeded.</param>
    /// <param name="problem">The reason, when parsing failed.</param>
    /// <returns>True when the arguments parsed.</returns>
    public static bool TryParse(IReadOnlyList<string> args, [NotNullWhen(true)] out AskArguments? parsed, out string problem)
    {
        parsed = null;
        if (!TryScan(args, out string? question, out Dictionary<string, string> values, out problem))
        {
            return false;
        }

        string provider = values.GetValueOrDefault("--provider", "anthropic");
        (ChatProvider Wire, ChatPreset Preset)? choice = provider switch
        {
            "anthropic" => (ChatProvider.Anthropic, ChatPreset.OpenAi),
            "openai" => (ChatProvider.OpenAiCompatible, ChatPreset.OpenAi),
            "mistral" => (ChatProvider.OpenAiCompatible, ChatPreset.Mistral),
            "local" => (ChatProvider.OpenAiCompatible, ChatPreset.Local),
            _ => null,
        };
        problem = (question, choice, values.GetValueOrDefault(BuildOption), values.GetValueOrDefault(ModelOption)) switch
        {
            (null or "", _, _, _) => UsageError.Required("question", "give the question to ask as one argument, quoted, before or after the options"),
            (_, null, _, _) => UsageError.InvalidChoice("--provider", provider, ["anthropic", "openai", "mistral", "local"]),
            (_, _, null, _) => UsageError.Required(BuildOption, "give --build with the build's Mids dump directory or .mbd file"),
            (_, _, _, null) => UsageError.Required(ModelOption, "give --model with the name of the model to ask"),
            _ => string.Empty,
        };
        if (problem.Length != 0)
        {
            return false;
        }

        parsed = new AskArguments(question!, values[BuildOption], choice!.Value.Wire, choice.Value.Preset, values[ModelOption], values.GetValueOrDefault("--base-url"), values.GetValueOrDefault("--api-key-env"), values.GetValueOrDefault("--mids-dir"));
        return true;
    }

    /// <summary>Splits the arguments into the question and the option values, and checks each value is usable.</summary>
    private static bool TryScan(IReadOnlyList<string> args, out string? question, out Dictionary<string, string> values, out string problem)
    {
        question = null;
        values = new(StringComparer.Ordinal);
        bool literal = false;
        int index = 0;
        while (index < args.Count)
        {
            string arg = args[index++];
            if (!literal && string.Equals(arg, "--", StringComparison.Ordinal))
            {
                literal = true;
                continue;
            }

            string name = OptionName(arg, literal);
            if (!Options.Contains(name, StringComparer.Ordinal))
            {
                if (Unrecognized(arg, literal, question) is { } unknown)
                {
                    problem = UsageError.Unrecognized(unknown, Options);
                    return false;
                }

                question = arg;
                continue;
            }

            if (arg.Contains('=', StringComparison.Ordinal))
            {
                values[name] = arg[(name.Length + 1)..];
            }
            else if (index < args.Count)
            {
                values[name] = args[index++];
            }
            else
            {
                problem = UsageError.MissingValue(name);
                return false;
            }
        }

        problem = ValueProblem(values);
        return problem.Length == 0;
    }

    private static string OptionName(string arg, bool literal)
    {
        return literal ? string.Empty : arg.Split('=')[0];
    }

    // An unknown option is named without its value, which could be a key.
    private static string? Unrecognized(string arg, bool literal, string? question)
    {
        if (!literal && arg.StartsWith('-'))
        {
            return arg.Split('=')[0];
        }

        return question is not null ? arg : null;
    }

    private static string ValueProblem(Dictionary<string, string> values)
    {
        if (values.FirstOrDefault(option => option.Value.Length == 0) is { Key: { } empty })
        {
            return $"argument {empty}: expected a non-empty value; give a value after {empty}";
        }

        if (values.TryGetValue("--api-key-env", out string? keyVariable) && !IsEnvironmentName(keyVariable))
        {
            // The name is echoed in the missing-key message, so a key passed here by mistake must not get that far.
            return "argument --api-key-env: takes the name of an environment variable, not a key; give the variable's name, such as ANTHROPIC_API_KEY";
        }

        return string.Empty;
    }

    private static bool IsEnvironmentName(string name)
    {
        return (char.IsAsciiLetter(name[0]) || name[0] == '_') && name.All(character => char.IsAsciiLetterOrDigit(character) || character == '_');
    }
}
