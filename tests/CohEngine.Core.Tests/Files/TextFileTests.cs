using System.Text;

using CohEngine.Core.Files;
using CohEngine.TestSupport;

namespace CohEngine.Core.Tests.Files;

public sealed class TextFileTests
{
    [Fact]
    public void Read_text_reads_every_line_ending_as_a_newline_and_keeps_a_byte_order_mark()
    {
        using TempTree tree = new();
        string path = tree.FullPath("a.txt");
        File.WriteAllBytes(path, [0xef, 0xbb, 0xbf, (byte)'a', (byte)'\r', (byte)'\n', (byte)'b', (byte)'\r', (byte)'c']);

        Assert.Equal("\ufeffa\nb\nc", TextFile.Read(path));
        File.WriteAllBytes(path, [0xff]);
        Assert.Throws<DecoderFallbackException>(() => TextFile.Read(path));
    }

    [Fact]
    public void Write_text_writes_utf8_without_a_byte_order_mark_and_keeps_the_line_endings()
    {
        using TempTree tree = new();
        string path = tree.FullPath("a.txt");

        TextFile.Write(path, "\u00e9\n");

        Assert.Equal("é\n"u8.ToArray(), File.ReadAllBytes(path));
    }

    [Fact]
    public void A_write_that_fails_leaves_the_old_file_whole_and_no_temporary_file()
    {
        using TempTree tree = new();
        string path = tree.Write("a.txt", "old\n");

        Assert.Throws<EncoderFallbackException>(() => TextFile.Write(path, "\ud800"));

        Assert.Equal("old\n", File.ReadAllText(path));
        Assert.Equal([path], Directory.GetFiles(tree.Root));
    }

    [Fact]
    public void A_file_another_process_holds_is_tried_three_times_then_named_and_left_whole()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows refuses to replace a file another handle holds open.");
        using TempTree tree = new();
        string path = tree.Write("a.txt", "old\n");
        List<TimeSpan> waits = [];

        IOException refused;
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            refused = Assert.Throws<IOException>(() => TextFile.Write(path, "new\n", waits.Add));
        }

        Assert.Equal($"{path} is in use by another process (or access to it is denied); it was tried 3 times; the system said: {refused.InnerException!.Message}", refused.Message);
        Assert.Equal(2, waits.Count);
        Assert.Equal("old\n", File.ReadAllText(path));
        Assert.Equal([path], Directory.GetFiles(tree.Root));
    }

    [Fact]
    public void A_temporary_file_that_cannot_be_cleaned_up_does_not_hide_the_error_about_the_target()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows refuses to replace a file another handle holds open.");
        using TempTree tree = new();
        string path = tree.Write("a.txt", "old\n");
        FileStream? temporaryHolder = null;

        IOException refused;
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            // After the first failed move, hold the temporary file too, so its cleanup fails as well.
            refused = Assert.Throws<IOException>(() => TextFile.Write(path, "new\n", _ => temporaryHolder ??= new FileStream(Directory.GetFiles(tree.Root, ".*.tmp").Single(), FileMode.Open, FileAccess.Read, FileShare.None)));
            temporaryHolder?.Dispose();
        }

        Assert.StartsWith($"{path} is in use by another process", refused.Message, StringComparison.Ordinal);
        Assert.Equal("old\n", File.ReadAllText(path));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void A_file_released_before_the_last_attempt_is_written(int heldThroughWaits)
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows refuses to replace a file another handle holds open.");
        using TempTree tree = new();
        string path = tree.Write("a.txt", "old\n");
        using FileStream holder = new(path, FileMode.Open, FileAccess.Read, FileShare.None);
        List<TimeSpan> waits = [];

        TextFile.Write(path, "new\n", wait =>
        {
            waits.Add(wait);
            if (waits.Count == heldThroughWaits)
            {
                holder.Dispose();
            }
        });

        Assert.Equal(heldThroughWaits, waits.Count);
        Assert.Equal("new\n", File.ReadAllText(path));
    }

    [Fact]
    public void An_append_adds_the_text_after_the_old_bytes_and_creates_a_missing_file()
    {
        using TempTree tree = new();
        string path = tree.FullPath("index.jsonl");

        TextFile.Append(path, "a\n");
        TextFile.Append(path, "é\n");

        Assert.Equal("a\né\n"u8.ToArray(), File.ReadAllBytes(path));
        Assert.Equal([path], Directory.GetFiles(tree.Root));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void An_append_to_a_file_released_before_the_last_attempt_is_written(int heldThroughWaits)
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows refuses to replace a file another handle holds open.");
        using TempTree tree = new();
        string path = tree.Write("index.jsonl", "a\n");
        using FileStream holder = new(path, FileMode.Open, FileAccess.Read, FileShare.None);
        List<TimeSpan> waits = [];

        TextFile.Append(path, "b\n", wait =>
        {
            waits.Add(wait);
            if (waits.Count == heldThroughWaits)
            {
                holder.Dispose();
            }
        });

        Assert.Equal(heldThroughWaits, waits.Count);
        Assert.Equal("a\nb\n", File.ReadAllText(path));
    }

    [Fact]
    public void An_append_to_a_file_another_process_holds_is_tried_three_times_then_named_and_left_whole()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows refuses to replace a file another handle holds open.");
        using TempTree tree = new();
        string path = tree.Write("index.jsonl", "a\n");
        List<TimeSpan> waits = [];

        IOException refused;
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            refused = Assert.Throws<IOException>(() => TextFile.Append(path, "b\n", waits.Add));
        }

        Assert.Equal($"{path} is in use by another process (or access to it is denied); it was tried 3 times; the system said: {refused.InnerException!.Message}", refused.Message);
        Assert.Equal(2, waits.Count);
        Assert.Equal("a\n", File.ReadAllText(path));
        Assert.Equal([path], Directory.GetFiles(tree.Root));
    }

    [Fact]
    public void A_delete_of_a_file_another_process_holds_is_tried_three_times_then_named_and_the_file_kept()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows refuses to delete a file another handle holds open.");
        using TempTree tree = new();
        string path = tree.Write("a.json", "old\n");
        List<TimeSpan> waits = [];

        IOException refused;
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            refused = Assert.Throws<IOException>(() => TextFile.Delete(path, waits.Add));
        }

        Assert.Equal($"{path} is in use by another process (or access to it is denied); it was tried 3 times; the system said: {refused.InnerException!.Message}", refused.Message);
        Assert.Equal(2, waits.Count);
        Assert.Equal("old\n", File.ReadAllText(path));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void A_delete_of_a_file_released_before_the_last_attempt_removes_it(int heldThroughWaits)
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows refuses to delete a file another handle holds open.");
        using TempTree tree = new();
        string path = tree.Write("a.json", "old\n");
        using FileStream holder = new(path, FileMode.Open, FileAccess.Read, FileShare.None);
        List<TimeSpan> waits = [];

        TextFile.Delete(path, wait =>
        {
            waits.Add(wait);
            if (waits.Count == heldThroughWaits)
            {
                holder.Dispose();
            }
        });

        Assert.Equal(heldThroughWaits, waits.Count);
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void A_failure_that_is_not_a_held_file_fails_at_once_with_no_wait()
    {
        using TempTree tree = new();
        string missing = tree.FullPath(Path.Join("gone", "a.json"));
        List<TimeSpan> waits = [];

        Assert.Throws<DirectoryNotFoundException>(() => TextFile.Write(missing, "x\n", waits.Add));
        Assert.Throws<DirectoryNotFoundException>(() => TextFile.Append(missing, "x\n", waits.Add));
        Assert.Throws<DirectoryNotFoundException>(() => TextFile.Delete(missing, waits.Add));
        Assert.Empty(waits);
    }

    [Fact]
    public void A_file_name_at_the_length_limit_can_be_written()
    {
        using TempTree tree = new();
        string path = tree.FullPath(new string('a', 250) + ".json");

        TextFile.Write(path, "{}\n");

        Assert.Equal("{}\n", File.ReadAllText(path));
        Assert.Equal([path], Directory.GetFiles(tree.Root));
    }
}
