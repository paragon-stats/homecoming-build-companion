using CohEngine.Core.Diagnostics;

namespace CohEngine.Core.Tests.Diagnostics;

// Expected values are what CPython 3.14's str methods return for the same text.
public sealed class PyTextStringTests
{
    [Fact]
    public void Strip_and_fold_use_python_white_space_including_the_file_separators()
    {
        string text = "\u001c\u00a0 a \u2003b\t\u001f";

        Assert.Equal("a \u2003b", PyText.Strip(text));
        Assert.Equal("a b", PyText.Fold(text));
        Assert.Equal(string.Empty, PyText.Fold(" \u3000 "));
        Assert.Equal(string.Empty, PyText.Strip("\u001d"));
    }

    [Fact]
    public void Split_lines_breaks_at_every_python_line_boundary()
    {
        Assert.Equal(["a", "b", "c", "d", "e", string.Empty, "f"], PyText.SplitLines("a\r\nb\rc\u2028d\u001ee\n\nf\n"));
        Assert.Equal(["x\u001fy"], PyText.SplitLines("x\u001fy"));
        Assert.Empty(PyText.SplitLines(string.Empty));
    }

    [Fact]
    public void Number_reads_any_script_s_decimal_digits_and_holds_at_the_long_range()
    {
        Assert.Equal(48, PyText.Number("48"));
        Assert.Equal(7, PyText.Number("\u0667"));
        Assert.Equal(long.MaxValue, PyText.Number("99999999999999999999"));
    }
}
