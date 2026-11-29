using System.Text;
using System.Text.Json;

using CohEngine.Core.Chain;
using CohEngine.Core.Diagnostics;

namespace CohEngine.Core.Tests.Diagnostics;

public sealed class InputErrorsTests
{
    private const string Given = "buildDir 'b'";

    private const string Missing = "dumps/archetypes.json";

    public static TheoryData<string, string, string> Failures => new()
    {
        {
            "missing file",
            $"E72: cannot read {Missing}: No such file or directory; check that the path exists and is readable",
            "E72: cannot read 'archetypes.json' (from buildDir 'b'): No such file or directory; check that the path exists and is readable"
        },
        {
            "missing folder",
            "E72: cannot read an input file: No such file or directory; check that the path exists and is readable",
            "E72: cannot read an input file (from buildDir 'b'): No such file or directory; check that the path exists and is readable"
        },
        {
            "unreadable file",
            "E72: cannot read an input file: denied; check that the path exists and is readable",
            "E72: cannot read an input file (from buildDir 'b'): the file could not be opened; check that the path exists and is readable"
        },
        {
            "not JSON",
            "E72: an input is missing a key or holds the wrong shape ('x' is an invalid start of a value.); re-dump the build or check the data matches its schema",
            "E72: an input is missing a key or holds the wrong shape (from buildDir 'b'); re-dump the build or check the data matches its schema"
        },
        {
            "not UTF-8",
            "E72: an input is missing a key or holds the wrong shape (not valid UTF-8); re-dump the build or check the data matches its schema",
            "E72: an input is missing a key or holds the wrong shape (from buildDir 'b'); re-dump the build or check the data matches its schema"
        },
        {
            "missing key",
            "E72: an input is missing a key or holds the wrong shape (no key 'Class'); re-dump the build or check the data matches its schema",
            "E72: an input is missing a key or holds the wrong shape (from buildDir 'b'); re-dump the build or check the data matches its schema"
        },
        {
            "wrong shape",
            "E72: an input is missing a key or holds the wrong shape (section header 'X' not found in Maths.mhd); re-dump the build or check the data matches its schema",
            "E72: an input is missing a key or holds the wrong shape (from buildDir 'b'); re-dump the build or check the data matches its schema"
        },
        {
            "coded shape",
            "E77: entry 1 names X, which powers.json lacks; re-dump the Mids data or replace the entry",
            "E77: entry 1 names X, which powers.json lacks; re-dump the Mids data or replace the entry"
        },
        {
            "coded argument",
            "E09: unknown archetype class name: 'X'",
            "E09: unknown archetype class name: 'X'"
        },
        {
            "coded unsupported",
            "E15: DPS for X requires a later port",
            "E15: DPS for X requires a later port"
        },
        {
            "engine",
            "E65: form 'Nova' is not a form of this build; choose one of 'base'",
            "E65: form 'Nova' is not a form of this build; choose one of 'base'"
        },
    };

    [Theory]
    [MemberData(nameof(Failures))]
    public void An_input_failure_has_one_coded_message_on_the_command_line_and_one_for_a_tool(string kind, string commandLine, string tool)
    {
        Exception exception = Of(kind);

        Assert.Equal((true, commandLine, tool), (InputErrors.Handles(exception), InputErrors.Message(exception), InputErrors.Message(exception, Given)));
    }

    [Fact]
    public void A_programming_error_is_not_an_input_failure()
    {
        Assert.False(InputErrors.Handles(new InvalidOperationException("bug")));
    }

    [Fact]
    public void The_message_needs_a_failure()
    {
        Assert.Throws<ArgumentNullException>(() => InputErrors.Message(null!));
    }

    private static Exception Of(string kind)
    {
        return kind switch
        {
            "missing file" => new FileNotFoundException("gone", Missing),
            "missing folder" => new DirectoryNotFoundException("no folder"),
            "unreadable file" => new UnauthorizedAccessException("denied"),
            "not JSON" => new JsonException("'x' is an invalid start of a value."),
            "not UTF-8" => new DecoderFallbackException("bad byte"),
            "missing key" => new MissingKeyException("Class"),
            "wrong shape" => new InvalidDataException("section header 'X' not found in Maths.mhd"),
            "coded shape" => new InvalidDataException("E77: entry 1 names X, which powers.json lacks; re-dump the Mids data or replace the entry"),
            "coded argument" => UnknownClass("X"),
            "coded unsupported" => new NotSupportedException("E15: DPS for X requires a later port"),
            _ => new EngineException("E65: form 'Nova' is not a form of this build; choose one of 'base'"),
        };
    }

    private static ArgumentException UnknownClass(string className)
    {
        return new ArgumentException($"E09: unknown archetype class name: '{className}'", nameof(className));
    }
}
