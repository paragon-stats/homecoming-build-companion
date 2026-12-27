using CohEngine.TestSupport;

namespace CohEngine.Core.Tests.Files;

public sealed class TempTreeTests
{
    [Fact]
    public async Task A_file_held_for_a_moment_does_not_stop_the_tree_from_being_deleted()
    {
        TempTree tree = new();
        FileStream held = new(tree.Write("held.txt", "text"), FileMode.Open, FileAccess.Read, FileShare.None);

        Task release = Task.Delay(TimeSpan.FromMilliseconds(300), TestContext.Current.CancellationToken).ContinueWith(_ => held.Dispose(), TestContext.Current.CancellationToken, TaskContinuationOptions.None, TaskScheduler.Default);
        tree.Dispose();
        await release.ConfigureAwait(true);

        Assert.False(Directory.Exists(tree.Root));
    }
}
