using CohEngine.Core.Chain;
using CohEngine.Core.Diagnostics;
using CohEngine.Core.SourceMaterial;

namespace CohEngine.Core.Data;

/// <summary>The <c>extract-canonical</c> subcommand: rebuilds <c>data/canonical/</c> from the City of Data raw-data zip.</summary>
public static class CanonicalExtractCommand
{
    private const string Usage = "usage: coh-engine extract-canonical [--zip ZIP] [--out-dir DIR] [--force]";

    private const string ZipPattern = "raw_data_homecoming-*.zip";

    private const string ZipOption = "--zip";

    private const string OutDirOption = "--out-dir";

    private const string ForceOption = "--force";

    /// <summary>Runs the subcommand.</summary>
    /// <param name="args">The arguments after <c>extract-canonical</c>; a repeated option's last value wins.</param>
    /// <param name="output">Where the summary goes.</param>
    /// <param name="error">Where errors go.</param>
    /// <param name="downloadsDirectory">Where the newest <c>raw_data_homecoming-*.zip</c> is picked from without <c>--zip</c>, or null for the user's Downloads folder.</param>
    /// <param name="repoRoot">The repository whose <c>data/canonical</c> is the target without <c>--out-dir</c>, or null to find it.</param>
    /// <returns>0 when extracted or already current, 1 on an input error, 2 on a usage error.</returns>
    public static int Run(IReadOnlyList<string> args, TextWriter output, TextWriter error, string? downloadsDirectory = null, string? repoRoot = null)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);
        if (UsageError.IsHelp(args))
        {
            output.Write(Usage + "\n");
            return 0;
        }

        if (!CommandOptions.TryParse(args, [ZipOption, OutDirOption], [ForceOption], out Dictionary<string, List<string>>? options, out string problem))
        {
            error.Write(UsageError.Text(Usage, "coh-engine extract-canonical", problem));
            return UsageError.ExitCode;
        }

        string? zip = options.GetValueOrDefault(ZipOption)?[^1];
        try
        {
            zip ??= NewestZip(downloadsDirectory ?? Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"));
            string destination = options.GetValueOrDefault(OutDirOption)?[^1] ?? Path.Join(repoRoot ?? ChainPaths.RepoRoot(), "data", "canonical");
            (string sha256, bool extracted) = CanonicalZip.Extract(zip, destination, options.ContainsKey(ForceOption));
            output.Write(extracted
                ? $"extracted {zip} (SHA256 {sha256}) into {destination} and wrote manifest.json\n"
                : $"{destination} already holds {zip} (SHA256 {sha256}, per manifest.json); pass --force to re-extract\n");
            return 0;
        }
        catch (Exception failure) when (InputErrors.Handles(failure))
        {
            error.Write($"error: {InputErrors.Message(failure)}\n");
            return 1;
        }
    }

    private static string NewestZip(string downloads)
    {
        FileInfo? newest = new DirectoryInfo(downloads).EnumerateFiles(ZipPattern).MaxBy(file => file.LastWriteTimeUtc);
        return newest?.FullName ?? throw new EngineException($"{ErrorCodes.E72}: cannot read {Path.Join(downloads, ZipPattern)}: No such file or directory; pass --zip <path>");
    }
}
