using System.Diagnostics;
using System.IO.Pipes;

namespace Vaporsoft.Miru;

/// <summary>Makes sure that Miru runs only once. A second Miru asks the first one to show its window, and ends.</summary>
internal sealed class RunningInstance : IDisposable
{
    /// <summary>How long a second Miru waits for the first one, which can still be starting.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>The name that both use.</summary>
    private readonly string _name;

    /// <summary>Tells the system that the name is taken, as long as the process lives.</summary>
    private readonly Mutex _mutex;

    /// <summary>Stops listening.</summary>
    private readonly CancellationTokenSource _stop = new();

    /// <summary>Looks for another Miru.</summary>
    /// <param name="name">The name that both use.</param>
    public RunningInstance(string name)
    {
        _name = name;
        _mutex = new Mutex(false, name, new() { CurrentUserOnly = true, CurrentSessionOnly = false }, out var isFirst);
        IsFirst = isFirst;
    }

    /// <summary>The name for this user. On Windows, a user can have more than one session.</summary>
    public static string StandardName
    {
        get
        {
            using var process = Process.GetCurrentProcess();
            return OperatingSystem.IsWindows() ? $"miru-{process.SessionId}" : $"miru-{Environment.UserName}";
        }
    }

    /// <summary>Whether no other Miru was running.</summary>
    public bool IsFirst { get; }

    /// <summary>Waits for a second Miru.</summary>
    /// <param name="show">Shows the window. It is called on another thread.</param>
    /// <returns>A task that ends when Miru ends.</returns>
    public async Task ListenAsync(Action show)
    {
        // Miru can end while it shows the window. The source of the token is gone then, but the token still works.
        var stop = _stop.Token;
        try
        {
            // One pipe for every request. With a new one each time, a Miru that asked just as the old one closed was lost.
            await using var pipe = new NamedPipeServerStream(_name, PipeDirection.Out, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            while (true)
            {
                await pipe.WaitForConnectionAsync(stop);
                show();
                pipe.Disconnect();
            }
        }
        catch (OperationCanceledException)
        {
            // Miru ends.
        }
    }

    /// <summary>Asks the first Miru to show its window. If it does not answer, there is nothing more to do.</summary>
    public void ShowFirst()
    {
        try
        {
            using var pipe = new NamedPipeClientStream(".", _name, PipeDirection.In, PipeOptions.CurrentUserOnly);
            pipe.Connect(Patience);

            // The first Miru closes the connection as its answer. Closing it here sooner would be an error there.
            pipe.ReadByte();
        }
        catch (Exception exception) when (exception is TimeoutException or IOException or UnauthorizedAccessException)
        {
            Trace.WriteLine($"Miru is running, but does not answer: {exception.Message}");
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _stop.Cancel();
        _stop.Dispose();
        _mutex.Dispose();
    }
}
