using CohEngine.TestSupport;

namespace CohEngine.Core.Tests.Files;

public sealed class TempTreeTests
{
    [Fact]
    public async Task A_file_held_for_a_moment_does_not_stop_the_tree_from_being_deleted()
    {
        string root;
        Task release;
        using (TempTree tree = new())
        {
            root = tree.Root;
            release = HoldAsync(tree.Write("held.txt", "text"));
        }

        await release.ConfigureAwait(true);

        Assert.False(Directory.Exists(root));
    }

    private static async Task HoldAsync(string path)
    {
        FileStream held = new(path, FileMode.Open, FileAccess.Read, FileShare.None);
        await using (held.ConfigureAwait(false))
        {
            await Task.Delay(TimeSpan.FromMilliseconds(300), TestContext.Current.CancellationToken).ConfigureAwait(false);
        }
    }
}
