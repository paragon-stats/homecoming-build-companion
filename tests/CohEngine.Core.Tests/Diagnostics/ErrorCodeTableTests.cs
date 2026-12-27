using System.Reflection;
using System.Text.RegularExpressions;

using CohEngine.Core.Diagnostics;
using CohEngine.Core.Registry;

namespace CohEngine.Core.Tests.Diagnostics;

public sealed partial class ErrorCodeTableTests
{
    [GeneratedRegex(@"[HP]-[A-Z]+-[0-9]+", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex RuleIdentifier { get; }

    [Fact]
    public void Every_row_is_for_an_error_code_or_a_rule_and_the_codes_no_tool_raises_have_none()
    {
        string[] codes = [.. typeof(ErrorCodes).GetFields(BindingFlags.Public | BindingFlags.Static).Select(field => (string)field.GetRawConstantValue()!)];

        Assert.All(ErrorCodeTable.Rows.Keys, code => Assert.True(codes.Contains(code, StringComparer.Ordinal) || RuleIdentifier.IsMatch(code), code));
        Assert.All([ErrorCodes.E10, ErrorCodes.E17, ErrorCodes.E57, ErrorCodes.E160, ErrorCodes.E190, ErrorCodes.E200, ErrorCodes.E210, ErrorCodes.E230, ErrorCodes.StreamTruncated], code => Assert.Null(ErrorCodeTable.RowFor(code)));
    }

    [Fact]
    public void Every_rule_the_registry_names_has_a_row_so_a_rule_a_tool_raises_is_never_sent_as_e232()
    {
        IEnumerable<string> named = RuleRegistry.Legality().Concat(RuleRegistry.HardLimits()).Concat(RuleRegistry.Slotting())
            .SelectMany(rule => RuleIdentifier.Matches(rule.Id + " " + rule.Summary).Select(match => match.Value));
        string[] rules = [.. named.Append("H-ENH-001").Append("H-ENH-002").Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];

        Assert.True(rules.Length > 20, string.Join(", ", rules));
        Assert.All(rules, rule => Assert.NotNull(ErrorCodeTable.RowFor(rule)));
        Assert.NotSame(ErrorCodeTable.RuleRow, ErrorCodeTable.RowFor("H-ENH-001"));
        Assert.NotSame(ErrorCodeTable.RuleRow, ErrorCodeTable.RowFor("H-ENH-002"));
    }

    [Fact]
    public void Every_row_is_one_line_with_no_semicolon_so_the_fix_stays_after_the_last_one()
    {
        Assert.All(ErrorCodeTable.Rows, row =>
        {
            Assert.False(string.IsNullOrWhiteSpace(row.Value.Summary), row.Key);
            Assert.False(string.IsNullOrWhiteSpace(row.Value.Fix), row.Key);
            Assert.DoesNotContain(row.Value.Summary + row.Value.Fix + string.Concat(row.Value.Fixes?.Values ?? []), character => character is ';' or '\n' or '\r');
        });
    }

    [Fact]
    public void An_expected_text_holds_no_path_or_semicolon()
    {
        Assert.All(ErrorCodeTable.ExpectedFiles.Concat(ErrorCodeTable.ExpectedValues), text => Assert.DoesNotContain(text, character => character is ';' or '/' or '\\' or ':'));
    }
}
