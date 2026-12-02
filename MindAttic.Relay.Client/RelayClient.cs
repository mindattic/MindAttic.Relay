using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NATS.Client.Core;

namespace MindAttic.Relay.Client;

/// <summary>
/// An app's one connection to the relay. Construction and <see cref="Start"/> never block or throw: connecting runs in
/// the background and keeps retrying with backoff while the relay is offline, and NATS reconnects without limit after.
/// </summary>
public sealed partial class RelayClient : IAsyncDisposable
{
    private readonly ILogger _logger;
    private readonly TimeSpan _retryWait;
    private readonly CancellationTokenSource _stopping = new();
    private readonly object _gate = new();
    private Task? _connectLoop;

    /// <summary>Builds the connection from <paramref name="options"/>; nothing connects until <see cref="Start"/>.</summary>
    public RelayClient(RelayOptions options, ILoggerFactory? loggerFactory = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.AppName);
        loggerFactory ??= NullLoggerFactory.Instance;
        _logger = loggerFactory.CreateLogger<RelayClient>();
        _retryWait = options.ReconnectWaitMax;
        AppName = options.AppName;
        Connection = new NatsConnection(BuildOpts(options, loggerFactory));
    }

    /// <summary>The app's name on the bus.</summary>
    public string AppName { get; }

    /// <summary>The underlying NATS connection, for publishing and subscribing.</summary>
    public INatsConnection Connection { get; }

    /// <summary>True while the connection to the relay is open.</summary>
    public bool IsConnected => Connection.ConnectionState == NatsConnectionState.Open;

    /// <summary>Starts connecting in the background and returns at once. Calling it again does nothing.</summary>
    public void Start()
    {
        lock (_gate)
        {
            if (_connectLoop is not null || _stopping.IsCancellationRequested) return;
            _connectLoop = Task.Run(ConnectLoopAsync);
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        _stopping.Cancel();
        try
        {
            await Connection.DisposeAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Relay connection for {App} failed to close cleanly", AppName);
        }

        Task? loop;
        lock (_gate) loop = _connectLoop;
        if (loop is not null) await loop.ConfigureAwait(false);
        _stopping.Dispose();
    }

    internal static NatsOpts BuildOpts(RelayOptions options, ILoggerFactory loggerFactory) => NatsOpts.Default with
    {
        Url = options.Url,
        Name = options.AppName,
        LoggerFactory = loggerFactory,
        RetryOnInitialConnect = true,
        ReconnectWaitMin = options.ReconnectWaitMin,
        ReconnectWaitMax = options.ReconnectWaitMax,
        MaxReconnectRetry = -1,
        AuthOpts = string.IsNullOrWhiteSpace(options.Credentials)
            ? NatsAuthOpts.Default
            : NatsAuthOpts.Default with { Creds = options.Credentials },
        TlsOpts = string.IsNullOrWhiteSpace(options.CaCertificatePem)
            ? NatsTlsOpts.Default
            : NatsTlsOpts.Default with { CaFile = options.CaCertificatePem },
    };

    private async Task ConnectLoopAsync()
    {
        while (!_stopping.IsCancellationRequested)
        {
            try
            {
                await Connection.ConnectAsync().ConfigureAwait(false);
                _logger.LogInformation("Relay connected for {App}", AppName);
                return;
            }
            catch (Exception ex) when (!_stopping.IsCancellationRequested)
            {
                _logger.LogWarning(ex, "Relay connect for {App} failed; retrying in {Wait}", AppName, _retryWait);
            }
            catch (Exception)
            {
                return;
            }

            try
            {
                await Task.Delay(_retryWait, _stopping.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }
}
