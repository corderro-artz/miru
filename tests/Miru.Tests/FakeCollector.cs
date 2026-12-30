using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace Vaporsoft.Miru.Tests;

/// <summary>A collector that gives what a test sends, and remembers what it was asked for.</summary>
/// <param name="options">What the application wants to read.</param>
internal sealed class FakeCollector(MachineSnapshotOptions options) : IMachineSnapshotCollector
{
    /// <summary>What the test sent.</summary>
    private readonly Channel<MachineSnapshot> _snapshots = Channel.CreateUnbounded<MachineSnapshot>();

    /// <summary>Whether a reading is on its way.</summary>
    private bool _isReading;

    /// <summary>Stops the reading.</summary>
    private CancellationToken _stop;

    /// <summary>What the application wants to read.</summary>
    public MachineSnapshotOptions Options { get; } = options;

    /// <summary>The interval, or null when the application reads once.</summary>
    public TimeSpan? Interval { get; private set; }

    /// <summary>Whether the application still reads.</summary>
    public bool IsActive => _isReading && !_stop.IsCancellationRequested;

    /// <summary>Whether the application made sure that it is not the helper.</summary>
    public bool CheckedHelper { get; private set; }

    /// <summary>Gives a snapshot to the application.</summary>
    /// <param name="snapshot">The snapshot.</param>
    public void Send(MachineSnapshot snapshot) => _snapshots.Writer.TryWrite(snapshot);

    /// <inheritdoc />
    public async Task<MachineSnapshot> CollectAsync(CancellationToken cancellationToken = default)
    {
        (_isReading, _stop) = (true, cancellationToken);
        var snapshot = await _snapshots.Reader.ReadAsync(cancellationToken);
        _isReading = false;
        return snapshot;
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<MachineSnapshot> PollAsync(TimeSpan interval, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        Interval = interval;
        while (true)
        {
            yield return await CollectAsync(cancellationToken);
        }
    }

    /// <inheritdoc />
    public Task<bool> TryRunHelperAsync(CancellationToken cancellationToken = default)
    {
        CheckedHelper = true;
        return Task.FromResult(false);
    }
}
