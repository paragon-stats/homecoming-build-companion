using System.Globalization;
using System.Numerics;
using System.Text.Json;

using CohEngine.Core.Registry;

namespace CohEngine.Core.BuildFile;

/// <summary>
/// Resolves a bare <c>.mbd</c> file for <c>validate</c> through the build-file reader. The header <c>Level</c> and
/// <c>PowerSets</c> are passed as written, because the <c>H-FMT</c> rules judge them as written. A <c>.mbd</c> has no
/// <c>Chosen</c> flag, so a granted pool sub-power counts as a pick (see <see cref="Mbd"/>).
/// </summary>
public sealed class MbdBuildSource : IMbdBuildSource
{
    /// <inheritdoc/>
    public MbdValidationInput Load(string path, SharedFileSet sharedFiles)
    {
        MbdDocument document = Mbd.ReadDocument(path);
        object? level = RawLevel(path);

        // A missing or null Level fails in ParseMbd (E118). Otherwise the header Level is judged as written, so the parsed integer is unused here; a number or bool token has no integer form to parse.
        MbdBuild build = Mbd.ParseMbd(level is null or string ? document : document with { Level = "0" });
        MbdDb database = Mbd.LoadMbdDb(sharedFiles);
        return new MbdValidationInput(
            Mbd.PowersFromBuild(build, database),
            Mbd.SlotsFromBuild(build, database),
            new MbdFormat(build.PowerSets, level, Mbd.IoBoundsByNid(database)));
    }

    // Python's json gives a str, a bool, an int of any size or a float; the rule prints its repr.
    private static object? RawLevel(string path)
    {
        using JsonDocument raw = JsonDocument.Parse(File.ReadAllBytes(path));
        if (!raw.RootElement.TryGetProperty("Level", out JsonElement level))
        {
            return null;
        }

        string token = level.GetRawText();
        return level.ValueKind switch
        {
            JsonValueKind.Number when token.AsSpan().IndexOfAny('.', 'e', 'E') >= 0 => double.Parse(token, CultureInfo.InvariantCulture),
            JsonValueKind.Number => BigInteger.Parse(token, CultureInfo.InvariantCulture),
            JsonValueKind.True or JsonValueKind.False => level.GetBoolean(),
            _ => level.GetString(),
        };
    }
}
