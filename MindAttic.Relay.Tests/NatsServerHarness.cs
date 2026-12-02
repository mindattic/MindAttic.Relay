using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using MindAttic.Relay.Cli.Server;

namespace MindAttic.Relay.Tests;

/// <summary>
/// A throwaway nats-server on a free loopback port. The exe comes from NATS_SERVER_EXE, the installed
/// RelayPaths.ServerExe(pin), or the pinned release downloaded and SHA-256 verified into a per-user cache.
/// </summary>
internal sealed class NatsServerHarness : IAsyncDisposable
{
    private static readonly SemaphoreSlim ExeLock = new(1, 1);
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(15);

    private readonly string _exe;
    private Process? _process;

    private NatsServerHarness(string exe, int port)
    {
        _exe = exe;
        Port = port;
    }

    public int Port { get; }

    public string Url => $"nats://127.0.0.1:{Port}";

    public bool IsRunning => _process is { HasExited: false };

    /// <summary>Picks a free port and finds the exe, without starting the server.</summary>
    public static async Task<NatsServerHarness> CreateAsync(CancellationToken ct = default) =>
        new(await ResolveExeAsync(ct), FreeLoopbackPort());

    /// <summary>Starts (or restarts) the server on <see cref="Port"/> and returns once it accepts connections.</summary>
    public async Task StartAsync(CancellationToken ct = default)
    {
        if (IsRunning)
        {
            return;
        }

        _process = Process.Start(new ProcessStartInfo(_exe)
        {
            ArgumentList = { "-a", "127.0.0.1", "-p", Port.ToString(), "-n", $"relay-test-{Port}" },
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        }) ?? throw new InvalidOperationException($"Could not start {_exe}.");
        _process.OutputDataReceived += (_, _) => { };
        _process.ErrorDataReceived += (_, _) => { };
        _process.BeginOutputReadLine();
        _process.BeginErrorReadLine();

        var deadline = DateTime.UtcNow + StartTimeout;
        while (DateTime.UtcNow < deadline)
        {
            if (_process.HasExited)
            {
                throw new InvalidOperationException($"nats-server exited with code {_process.ExitCode} on port {Port}.");
            }
            if (await AcceptsAsync(ct))
            {
                return;
            }
            await Task.Delay(50, ct);
        }
        throw new TimeoutException($"nats-server did not listen on 127.0.0.1:{Port} within {StartTimeout.TotalSeconds}s.");
    }

    public async Task StopAsync()
    {
        if (_process is null)
        {
            return;
        }
        if (!_process.HasExited)
        {
            _process.Kill(entireProcessTree: true);
            await _process.WaitForExitAsync();
        }
        _process.Dispose();
        _process = null;
    }

    public ValueTask DisposeAsync() => new(StopAsync());

    private async Task<bool> AcceptsAsync(CancellationToken ct)
    {
        using var client = new TcpClient();
        try
        {
            await client.ConnectAsync(IPAddress.Loopback, Port, ct);
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }

    private static int FreeLoopbackPort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            return ((IPEndPoint)listener.LocalEndpoint).Port;
        }
        finally
        {
            listener.Stop();
        }
    }

    private static async Task<string> ResolveExeAsync(CancellationToken ct)
    {
        var fromEnv = Environment.GetEnvironmentVariable("NATS_SERVER_EXE");
        if (!string.IsNullOrWhiteSpace(fromEnv))
        {
            return File.Exists(fromEnv)
                ? fromEnv
                : throw new FileNotFoundException($"NATS_SERVER_EXE points at {fromEnv}, which does not exist.", fromEnv);
        }

        var pin = ServerPin.Load();
        var installed = RelayPaths.ServerExe(pin.Version);
        if (File.Exists(installed))
        {
            return installed;
        }

        await ExeLock.WaitAsync(ct);
        try
        {
            return await DownloadToCacheAsync(pin, ct);
        }
        finally
        {
            ExeLock.Release();
        }
    }

    private static async Task<string> DownloadToCacheAsync(ServerPin pin, CancellationToken ct)
    {
        var cache = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MindAttic", "Relay", "test-cache", pin.Version);
        var exe = Path.Combine(cache, "nats-server.exe");
        if (File.Exists(exe))
        {
            return exe;
        }

        Directory.CreateDirectory(cache);
        var zip = Path.Combine(cache, Path.GetFileName(new Uri(pin.Url).LocalPath));
        var partialZip = zip + ".partial";
        using (var http = new HttpClient())
        await using (var source = await http.GetStreamAsync(pin.Url, ct))
        await using (var target = File.Create(partialZip))
        {
            await source.CopyToAsync(target, ct);
        }
        File.Move(partialZip, zip, overwrite: true);
        await ServerDownload.VerifyAsync(zip, pin.Sha256, ct);

        using (var archive = ZipFile.OpenRead(zip))
        {
            var entry = archive.GetEntry(pin.ExeEntry)
                ?? throw new InvalidDataException($"{Path.GetFileName(zip)} has no {pin.ExeEntry}.");
            var partialExe = exe + ".partial";
            entry.ExtractToFile(partialExe, overwrite: true);
            File.Move(partialExe, exe, overwrite: true);
        }
        File.Delete(zip);
        return exe;
    }
}
