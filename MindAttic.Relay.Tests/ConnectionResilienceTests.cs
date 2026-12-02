using System.Diagnostics;
using NATS.Client.Core;
using NUnit.Framework;

namespace MindAttic.Relay.Tests;

/// <summary>The connection behaviour the relay client relies on, against a real throwaway nats-server.</summary>
[NonParallelizable]
public class ConnectionResilienceTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(15);

    private NatsServerHarness _server = null!;

    [SetUp]
    public async Task SetUp() => _server = await NatsServerHarness.CreateAsync();

    [TearDown]
    public async Task TearDown() => await _server.DisposeAsync();

    [Test]
    public async Task Starting_offline_does_not_block_or_throw()
    {
        await using var connection = Connect();

        var watch = Stopwatch.StartNew();
        var connecting = connection.ConnectAsync().AsTask();
        watch.Stop();
        await Task.Delay(TimeSpan.FromSeconds(1));

        Assert.That(watch.Elapsed, Is.LessThan(TimeSpan.FromSeconds(1)));
        Assert.That(connecting.IsFaulted, Is.False);
        Assert.That(connection.ConnectionState, Is.Not.EqualTo(NatsConnectionState.Open));
    }

    [Test]
    public async Task Connects_once_the_server_starts()
    {
        await using var connection = Connect();
        var connecting = connection.ConnectAsync().AsTask();
        await Task.Delay(TimeSpan.FromMilliseconds(500));

        await _server.StartAsync();
        await connecting.WaitAsync(Patience);

        Assert.That(connection.ConnectionState, Is.EqualTo(NatsConnectionState.Open));
        await connection.PingAsync().AsTask().WaitAsync(Patience);
    }

    [Test]
    public async Task Reconnects_after_the_server_restarts()
    {
        await _server.StartAsync();
        await using var connection = Connect();
        await connection.ConnectAsync().AsTask().WaitAsync(Patience);

        await _server.StopAsync();
        await WaitForAsync(() => connection.ConnectionState != NatsConnectionState.Open);
        await _server.StartAsync();
        await WaitForAsync(() => connection.ConnectionState == NatsConnectionState.Open);

        await connection.PingAsync().AsTask().WaitAsync(Patience);
    }

    private NatsConnection Connect() => new(NatsOpts.Default with
    {
        Url = _server.Url,
        Name = "relay-tests",
        RetryOnInitialConnect = true,
        MaxReconnectRetry = -1,
        ReconnectWaitMin = TimeSpan.FromMilliseconds(100),
        ReconnectWaitMax = TimeSpan.FromMilliseconds(500),
    });

    private static async Task WaitForAsync(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow + Patience;
        while (!condition())
        {
            if (DateTime.UtcNow > deadline)
            {
                Assert.Fail($"Still waiting after {Patience.TotalSeconds}s.");
            }
            await Task.Delay(50);
        }
    }
}
