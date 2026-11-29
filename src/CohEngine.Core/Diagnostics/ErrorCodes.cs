namespace CohEngine.Core.Diagnostics;

/// <summary>The engine's stable error codes; each keeps its number and the message its Python module gives it.</summary>
public static class ErrorCodes
{
    /// <summary>A magnitude cannot be computed.</summary>
    public const string E08 = "E08";

    /// <summary>An unknown archetype class name.</summary>
    public const string E09 = "E09";

    /// <summary>A diagnostic severity outside error, warning and info.</summary>
    public const string E10 = "E10";

    /// <summary>The slot, enhancement and table inputs were not supplied together.</summary>
    public const string E11 = "E11";

    /// <summary>A set database was supplied without its companion inputs.</summary>
    public const string E14 = "E14";

    /// <summary>A damage-per-second input error.</summary>
    public const string E15 = "E15";

    /// <summary>A profile target references a breakpoint path that is absent or not numeric.</summary>
    public const string E16 = "E16";

    /// <summary>A profile target names an unknown scoring metric.</summary>
    public const string E17 = "E17";

    /// <summary>A profile target uses an unknown comparison operator.</summary>
    public const string E18 = "E18";

    /// <summary>An archetype name matches no canonical key.</summary>
    public const string E19 = "E19";

    /// <summary>An incarnate sub-power error.</summary>
    public const string E20 = "E20";

    /// <summary>Incarnates were supplied without the enhancement inputs.</summary>
    public const string E21 = "E21";

    /// <summary>A power name does not resolve.</summary>
    public const string E22 = "E22";

    /// <summary>A damage-source error.</summary>
    public const string E30 = "E30";

    /// <summary>A damage-model input error.</summary>
    public const string E31 = "E31";

    /// <summary>No canonical archetype file.</summary>
    public const string E32 = "E32";

    /// <summary>A canonical data error.</summary>
    public const string E33 = "E33";

    /// <summary>No canonical power file.</summary>
    public const string E35 = "E35";

    /// <summary>A damage-reference error.</summary>
    public const string E36 = "E36";

    /// <summary>A damage-reference error.</summary>
    public const string E37 = "E37";

    /// <summary>A damage-reference error.</summary>
    public const string E38 = "E38";

    /// <summary>An attack-profile error.</summary>
    public const string E40 = "E40";

    /// <summary>The build index differs between dump files.</summary>
    public const string E41 = "E41";

    /// <summary>An attack-profile error.</summary>
    public const string E42 = "E42";

    /// <summary>An attack-profile error.</summary>
    public const string E43 = "E43";

    /// <summary>A timeline availability error.</summary>
    public const string E45 = "E45";

    /// <summary>A build-spec pick error.</summary>
    public const string E46 = "E46";

    /// <summary>A build-spec error.</summary>
    public const string E47 = "E47";

    /// <summary>A build-spec error.</summary>
    public const string E48 = "E48";

    /// <summary>A build-spec slot-budget error.</summary>
    public const string E49 = "E49";

    /// <summary>A damage-model assumption is out of range.</summary>
    public const string E50 = "E50";

    /// <summary>An aura assumption error.</summary>
    public const string E55 = "E55";

    /// <summary>A hybrid melee-share assumption error.</summary>
    public const string E56 = "E56";

    /// <summary>A target resistance assumption error.</summary>
    public const string E57 = "E57";

    /// <summary>A pet entity error.</summary>
    public const string E60 = "E60";

    /// <summary>A pet entity or table error.</summary>
    public const string E61 = "E61";

    /// <summary>A pet damage error.</summary>
    public const string E62 = "E62";

    /// <summary>A pet damage error.</summary>
    public const string E63 = "E63";

    /// <summary>A chain report error.</summary>
    public const string E64 = "E64";

    /// <summary>A chain report form or directory error.</summary>
    public const string E65 = "E65";

    /// <summary>A chain report error.</summary>
    public const string E66 = "E66";

    /// <summary>A chain assumption is malformed.</summary>
    public const string E67 = "E67";

    /// <summary>A chain target is malformed.</summary>
    public const string E68 = "E68";

    /// <summary>A movement mode is unknown.</summary>
    public const string E69 = "E69";

    /// <summary>A standoff distance is invalid.</summary>
    public const string E70 = "E70";

    /// <summary>No power in a powerset.</summary>
    public const string E71 = "E71";

    /// <summary>An input file cannot be read, or lacks a key.</summary>
    public const string E72 = "E72";

    /// <summary>A build file has the wrong number of power sets.</summary>
    public const string E73 = "E73";

    /// <summary>A build file error.</summary>
    public const string E74 = "E74";

    /// <summary>A build file header level error.</summary>
    public const string E75 = "E75";

    /// <summary>A build file class or inherent-power error.</summary>
    public const string E76 = "E76";

    /// <summary>A build file entry does not resolve.</summary>
    public const string E77 = "E77";

    /// <summary>A build file enhancement error.</summary>
    public const string E78 = "E78";

    /// <summary>An assembly input error.</summary>
    public const string E85 = "E85";

    /// <summary>An assembly input error.</summary>
    public const string E86 = "E86";

    /// <summary>An assembly input error.</summary>
    public const string E88 = "E88";

    /// <summary>An assembly input error.</summary>
    public const string E89 = "E89";

    /// <summary>An assembly input error.</summary>
    public const string E90 = "E90";

    /// <summary>A GrantPower effect error.</summary>
    public const string E91 = "E91";

    /// <summary>An assembly effect error.</summary>
    public const string E92 = "E92";

    /// <summary>An assembly effect error.</summary>
    public const string E93 = "E93";

    /// <summary>An assembly effect error.</summary>
    public const string E94 = "E94";

    /// <summary>A read ran past the end of a binary buffer.</summary>
    public const string StreamTruncated = "E110";

    /// <summary>A 7-bit encoded length prefix ran past five groups.</summary>
    public const string LengthPrefixTooLong = "E111";

    /// <summary>A share block lacks its header, payload line or well-formed header items.</summary>
    public const string ShareEnvelope = "E112";

    /// <summary>A share payload is not decodable: wrong format, bad hex, size mismatch or a zlib failure.</summary>
    public const string SharePayload = "E113";

    /// <summary>A binary build holds no magic number.</summary>
    public const string MagicMissing = "E114";

    /// <summary>A binary build was saved by a newer version than the reader knows.</summary>
    public const string VersionTooNew = "E115";

    /// <summary>A binary build uses a form the reader does not support, or names an unknown class.</summary>
    public const string Unsupported = "E116";

    /// <summary>An enum ordinal or name is outside its table.</summary>
    public const string EnumOutOfRange = "E117";

    /// <summary>A JSON document is unreadable: invalid JSON, a missing required field or a missing BuiltWith block.</summary>
    public const string DocumentUnreadable = "E118";

    /// <summary>A length-prefixed string is not valid UTF-8.</summary>
    public const string StringEncoding = "E119";

    // E160-E169: the MCP surface and validate --expect.

    /// <summary>A <c>validate --expect</c> claim does not match the computed number.</summary>
    public const string E160 = "E160";

    /// <summary>A <c>validate --expect</c> names neither a registered metric nor a <c>defense.&lt;type&gt;</c> or <c>resistance.&lt;type&gt;</c> total.</summary>
    public const string E161 = "E161";

    /// <summary>A <c>validate --expect</c> value is not valid for the number it names.</summary>
    public const string E162 = "E162";

    /// <summary>A <c>validate --expect</c> was given a <c>.mbd</c> file, which this build cannot compute.</summary>
    public const string E163 = "E163";

    /// <summary>A build, shared dump directory or other path a command or an MCP tool was given does not exist, or is a directory where a file is needed.</summary>
    public const string E164 = "E164";

    /// <summary>An MCP set lookup names a set the loaded data does not hold; the tool answers with an unknown result.</summary>
    public const string E166 = "E166";

    /// <summary>An MCP power lookup names a power the dump does not hold; the tool answers with an unknown result.</summary>
    public const string E167 = "E167";

    /// <summary>The shared enum maps do not cover an index in the build's totals.</summary>
    public const string E168 = "E168";

    // E180-E189: the MCP surface second pass.

    /// <summary>An MCP tool or the CLI <c>score</c> or <c>chain</c> command, which compute from a Mids dump, was given a <c>.mbd</c> file, which carries no effect data.</summary>
    public const string E180 = "E180";

    // E190-E199: extract-canonical.

    /// <summary>Two entries of the City of Data raw-data zip map to one canonical path.</summary>
    public const string E190 = "E190";

    /// <summary>An entry of the City of Data raw-data zip resolves outside the target folder.</summary>
    public const string E191 = "E191";

    /// <summary>The target folder of <c>extract-canonical</c> cannot be created or written: it names a file, is read-only, or the disk is full.</summary>
    public const string E192 = "E192";

    // E200-E209: patch-notes.

    /// <summary>A page fetch failed: a network error, a timeout or an HTTP error status.</summary>
    public const string E200 = "E200";

    /// <summary>A site's robots.txt answered 401 or 403, so nothing on that site is fetched.</summary>
    public const string E201 = "E201";

    /// <summary>A site's robots.txt could not be read (a 5xx status or a network error), so nothing on that site is fetched.</summary>
    public const string E202 = "E202";

    /// <summary>The Release Notes category browser could not be read.</summary>
    public const string E203 = "E203";

    /// <summary>The Paragon Wiki Archive's patch-notes index could not be read.</summary>
    public const string E204 = "E204";

    /// <summary>A page of a beta patch-notes listing could not be read, so its threads are missing from the run.</summary>
    public const string E205 = "E205";

    /// <summary>Information, not an error: an entry parsed to no change lines; it is still recorded and the exit code is unchanged.</summary>
    public const string E206 = "E206";

    /// <summary>The canonical tree names no powerset, so no heading could fill <c>powerset</c>; the run stops before anything is fetched or written.</summary>
    public const string E207 = "E207";

    /// <summary>A source was not read completely, so its records on disk and its index rows are left as they are.</summary>
    public const string E208 = "E208";

    /// <summary>An entry's file name, from its page date and URL, or an index row's file name is not a plain name inside the output folder.</summary>
    public const string E209 = "E209";

    // E210-E219: source-manifest.

    /// <summary>The source-material root is missing or is not a directory.</summary>
    public const string E210 = "E210";

    /// <summary>The source-material root holds no capture with front matter.</summary>
    public const string E211 = "E211";

    /// <summary>A capture's front matter has no title; every such capture is named and no manifest is written.</summary>
    public const string E212 = "E212";

    /// <summary>Every capture under the root was withheld by the name filter, so no manifest is written.</summary>
    public const string E213 = "E213";

    /// <summary>The manifest file could not be written.</summary>
    public const string E214 = "E214";

    /// <summary>The name filter has no name to withhold (<c>COH_BANNED_NAMES</c> unset or empty, and no usable git user name), so no manifest is written.</summary>
    public const string E215 = "E215";

    /// <summary>A line of a <c>guides.jsonl</c> ledger is not a ledger row, or the ledger is not valid UTF-8.</summary>
    public const string E216 = "E216";

    /// <summary>A capture file is not valid UTF-8.</summary>
    public const string E217 = "E217";

    // E220-E229: patch-notes, second block.

    /// <summary>The site's robots.txt disallows a URL, so it is not fetched.</summary>
    public const string E220 = "E220";

    /// <summary>A URL is not fetched because the site's robots.txt was refused or could not be read.</summary>
    public const string E221 = "E221";

    /// <summary>A link or a redirect names a host other than the site being read, so it is not fetched.</summary>
    public const string E222 = "E222";

    /// <summary>A page took a parsing pattern past its time limit, so its source stops there and counts as not read completely.</summary>
    public const string E223 = "E223";

    /// <summary>A file under the patch-notes output folder or its cache could not be read or written.</summary>
    public const string E224 = "E224";

    /// <summary>An index line or a record file of the patch-notes folder is not what the command wrote: not JSON, the wrong shape, or not UTF-8.</summary>
    public const string E225 = "E225";

    /// <summary>A beta listing declares more pages than are read, so its source counts as not read completely.</summary>
    public const string E226 = "E226";

    /// <summary>A listing page answered but named no link, as a maintenance page does, so its source counts as not read completely.</summary>
    public const string E227 = "E227";

    // E230-E239: command lines and tool arguments.

    /// <summary>A command line the command does not take: an unknown command or option, a missing value, or a value outside its choices; the exit code is 2.</summary>
    public const string E230 = "E230";

    /// <summary>A tool argument is missing, or is not a value the tool takes.</summary>
    public const string E231 = "E231";

    /// <summary>An MCP tool failed for a reason the server does not describe to the client: not an input the client can change.</summary>
    public const string E232 = "E232";
}
