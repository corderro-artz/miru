namespace Vaporsoft.Miru.Tests;

/// <summary>Checks that Miru runs only once.</summary>
public sealed class RunningInstanceTests
{
    /// <summary>A second Miru finds the first one and asks it to show its window, as often as it is started.</summary>
    /// <returns>A task that ends with the test.</returns>
    [Fact]
    public async Task SecondShowsTheFirst()
    {
        var name = $"miru-{Guid.NewGuid():N}"[..20];
        using var shown = new SemaphoreSlim(0);
        using (var first = new RunningInstance(name))
        {
            Assert.True(first.IsFirst);
            _ = first.ListenAsync(() => shown.Release());
            for (var i = 0; i < 3; i++)
            {
                // Another thread takes the place of another process, because a thread that owns the name gets it again.
                await Task.Run(
                    () =>
                    {
                        using var second = new RunningInstance(name);
                        Assert.False(second.IsFirst);
                        second.ShowFirst();
                    },
                    TestContext.Current.CancellationToken);
                Assert.True(await shown.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
            }
        }

        using var next = new RunningInstance(name);
        Assert.True(next.IsFirst);
    }

    /// <summary>Miru can end at the moment when a second one asks for it. Then it stops listening, without an error.</summary>
    /// <returns>A task that ends with the test.</returns>
    [Fact]
    public async Task ListeningEndsWithMiru()
    {
        var name = $"miru-{Guid.NewGuid():N}"[..20];
        var first = new RunningInstance(name);
        var listening = first.ListenAsync(first.Dispose);
        await Task.Run(
            () =>
            {
                using var second = new RunningInstance(name);
                second.ShowFirst();
            },
            TestContext.Current.CancellationToken);
        await listening.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
    }
}
