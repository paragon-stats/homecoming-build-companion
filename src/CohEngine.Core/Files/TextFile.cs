using System.Globalization;
using System.Text;

namespace CohEngine.Core.Files;

/// <summary>Reads and writes UTF-8 text files; a write replaces the file whole, retrying while another process holds it.</summary>
public static class TextFile
{
    /// <summary>The tries at replacing or deleting a file another process holds before the write fails.</summary>
    private const int FileAttempts = 3;

    private const int ErrorSharingViolation = 32;

    private const int ErrorLockViolation = 33;

    private static readonly TimeSpan FileRetryWait = TimeSpan.FromMilliseconds(100);

    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>Python's <c>Path.read_text(encoding="utf-8")</c>: strict UTF-8, a byte-order mark kept, and every <c>\r\n</c> and <c>\r</c> read as <c>\n</c>.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The text.</returns>
    /// <exception cref="DecoderFallbackException">The file is not valid UTF-8.</exception>
    public static string Read(string path)
    {
        string text = StrictUtf8.GetString(File.ReadAllBytes(path));
        return text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
    }

    /// <summary>
    /// Python's <c>Path.write_text(text, encoding="utf-8", newline="\n")</c>: UTF-8 without a byte-order mark, the text as
    /// given. The text goes to a temporary file beside the target, which then replaces it, so a failed write leaves the
    /// old file whole.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <param name="text">The text.</param>
    /// <exception cref="IOException">Another process held the file through every attempt to replace it.</exception>
    public static void Write(string path, string text)
    {
        Write(path, text, Thread.Sleep);
    }

    /// <summary>Appends text to a file as UTF-8, creating it when missing; the old bytes and the text replace the file whole, as <see cref="Write(string, string)"/> does.</summary>
    /// <param name="path">The file.</param>
    /// <param name="text">The text.</param>
    /// <exception cref="IOException">Another process held the file through every attempt to replace it.</exception>
    public static void Append(string path, string text)
    {
        Append(path, text, Thread.Sleep);
    }

    /// <summary>Deletes a file, retrying while another process holds it, as <see cref="Write(string, string)"/> does.</summary>
    /// <param name="path">The file.</param>
    /// <exception cref="IOException">Another process held the file through every attempt to delete it.</exception>
    public static void Delete(string path)
    {
        Delete(path, Thread.Sleep);
    }

    /// <summary>As <see cref="Write(string, string)"/>, waiting between attempts with <paramref name="wait"/>.</summary>
    /// <param name="path">The file.</param>
    /// <param name="text">The text.</param>
    /// <param name="wait">Waits the given time.</param>
    internal static void Write(string path, string text, Action<TimeSpan> wait)
    {
        byte[] content = StrictUtf8.GetBytes(text);
        Replace(Path.GetFullPath(path), () => content, wait);
    }

    /// <summary>As <see cref="Delete(string)"/>, waiting between attempts with <paramref name="wait"/>.</summary>
    /// <param name="path">The file.</param>
    /// <param name="wait">Waits the given time.</param>
    internal static void Delete(string path, Action<TimeSpan> wait)
    {
        Retried(Path.GetFullPath(path), () => File.Delete(path), wait);
    }

    /// <summary>As <see cref="Append(string, string)"/>, waiting between attempts with <paramref name="wait"/>.</summary>
    /// <param name="path">The file.</param>
    /// <param name="text">The text.</param>
    /// <param name="wait">Waits the given time.</param>
    internal static void Append(string path, string text, Action<TimeSpan> wait)
    {
        string full = Path.GetFullPath(path);
        byte[] added = StrictUtf8.GetBytes(text);
        Replace(full, () => File.Exists(full) ? [.. File.ReadAllBytes(full), .. added] : added, wait);
    }

    /// <summary>
    /// Writes the content to a temporary file beside the target, which then replaces it, so a failed write leaves the old
    /// file whole; reading the content and replacing the file are retried while another process holds it.
    /// </summary>
    private static void Replace(string full, Func<byte[]> content, Action<TimeSpan> wait)
    {
        // A short name of its own, so a target name at the length limit still leaves room for it.
        string temporary = Path.Join(Path.GetDirectoryName(full), "." + Path.GetRandomFileName() + ".tmp");
        try
        {
            Retried(
                full,
                () =>
                {
                    File.WriteAllBytes(temporary, content());
                    File.Move(temporary, full, overwrite: true);
                },
                wait);
        }
        finally
        {
            RemoveTemporary(temporary);
        }
    }

    /// <summary>Deletes the temporary file when it can; a file someone else holds, or a folder gone, leaves it behind rather than replace the error already in flight.</summary>
    private static void RemoveTemporary(string temporary)
    {
        try
        {
            File.Delete(temporary);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Best effort: a stray .tmp file costs nothing, losing the caller's real error costs the diagnosis.
        }
    }

    /// <summary>Runs a replace or delete of <paramref name="path"/>, retrying while another process holds the file; the last refusal names it.</summary>
    private static void Retried(string path, Action change, Action<TimeSpan> wait)
    {
        for (int attempt = 1; attempt < FileAttempts; attempt++)
        {
            try
            {
                change();
                return;
            }
            catch (Exception exception) when (IsHeld(exception))
            {
                wait(FileRetryWait);
            }
        }

        try
        {
            change();
        }
        catch (Exception exception) when (IsHeld(exception))
        {
            throw new IOException(string.Create(CultureInfo.InvariantCulture, $"{path} is in use by another process (or access to it is denied); it was tried {FileAttempts} times; the system said: {exception.Message}"), exception);
        }
    }

    /// <summary>Whether a failure is a sharing or lock violation, or access denied, as Windows reports a file another handle holds.</summary>
    private static bool IsHeld(Exception exception)
    {
        return exception is UnauthorizedAccessException || (exception is IOException && (exception.HResult & 0xFFFF) is ErrorSharingViolation or ErrorLockViolation);
    }
}
