namespace MindAttic.Relay.Client;

/// <summary>A running <see cref="RelayClient.SubscribeAsync"/> consumer. Disposing it stops handing out messages.</summary>
public sealed class RelaySubscription : IAsyncDisposable
{
    private readonly CancellationTokenSource _stopping;
    private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private Task _loop = Task.CompletedTask;

    internal RelaySubscription(string stream, string durable, CancellationTokenSource stopping)
    {
        Stream = stream;
        Durable = durable;
        _stopping = stopping;
    }

    /// <summary>The stream it reads.</summary>
    public string Stream { get; }

    /// <summary>The durable consumer's name.</summary>
    public string Durable { get; }

    /// <summary>Completes once the durable consumer exists on the server and messages are being pulled.</summary>
    public Task Ready => _ready.Task;

    internal void MarkReady() => _ready.TrySetResult();

    internal void Run(Func<CancellationToken, Task> loop) => _loop = Task.Run(() => loop(_stopping.Token));

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        _stopping.Cancel();
        _ready.TrySetCanceled();
        await _loop.ConfigureAwait(false);
        _stopping.Dispose();
    }
}
