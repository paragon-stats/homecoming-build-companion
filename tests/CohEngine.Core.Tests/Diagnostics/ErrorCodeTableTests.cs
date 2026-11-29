using System.Reflection;

using CohEngine.Core.Diagnostics;

namespace CohEngine.Core.Tests.Diagnostics;

public sealed class ErrorCodeTableTests
{
    [Fact]
    public void Every_row_is_for_an_error_code_and_the_codes_no_tool_raises_have_none()
    {
        string[] codes = [.. typeof(ErrorCodes).GetFields(BindingFlags.Public | BindingFlags.Static).Select(field => (string)field.GetRawConstantValue()!)];

        Assert.Subset(codes.ToHashSet(StringComparer.Ordinal), ErrorCodeTable.Rows.Keys.ToHashSet(StringComparer.Ordinal));
        Assert.All([ErrorCodes.E10, ErrorCodes.E17, ErrorCodes.E57, ErrorCodes.E160, ErrorCodes.E190, ErrorCodes.E200, ErrorCodes.E210, ErrorCodes.E230, ErrorCodes.StreamTruncated], code => Assert.False(ErrorCodeTable.Rows.ContainsKey(code), code));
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
