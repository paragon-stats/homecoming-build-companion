using System.Reflection;

using CohEngine.Core.Diagnostics;

namespace CohEngine.Core.Tests.Diagnostics;

public sealed class ErrorCodeTableTests
{
    [Fact]
    public void Every_error_code_has_one_row_with_a_summary_and_a_fix_and_no_row_is_for_another_code()
    {
        string[] codes = [.. typeof(ErrorCodes).GetFields(BindingFlags.Public | BindingFlags.Static).Select(field => (string)field.GetRawConstantValue()!).Order(StringComparer.Ordinal)];

        Assert.Equal(codes, ErrorCodeTable.Rows.Keys.Order(StringComparer.Ordinal), StringComparer.Ordinal);
    }

    [Fact]
    public void Every_row_is_one_line_with_no_semicolon_so_the_fix_stays_after_the_last_one()
    {
        Assert.All(ErrorCodeTable.Rows, row =>
        {
            Assert.False(string.IsNullOrWhiteSpace(row.Value.Summary), row.Key);
            Assert.False(string.IsNullOrWhiteSpace(row.Value.Fix), row.Key);
            Assert.DoesNotContain(row.Value.Summary + row.Value.Fix, character => character is ';' or '\n' or '\r');
        });
    }

    [Fact]
    public void An_expected_text_holds_no_path_or_semicolon()
    {
        Assert.All(ErrorCodeTable.ExpectedFiles.Concat(ErrorCodeTable.ExpectedValues), text => Assert.DoesNotContain(text, character => character is ';' or '/' or '\\' or ':'));
    }
}
