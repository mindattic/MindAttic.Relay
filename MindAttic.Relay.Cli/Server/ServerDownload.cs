using System.IO.Compression;
using System.Security.Cryptography;

namespace MindAttic.Relay.Cli.Server;

/// <summary>Fetches the pinned nats-server release and refuses any download whose SHA-256 isn't the pinned one.</summary>
internal static class ServerDownload
{
    /// <summary>Returns the path of nats-server.exe for <paramref name="pin"/>, downloading and verifying it first if needed.</summary>
    public static async Task<string> EnsureServerAsync(ServerPin pin, HttpClient http, CancellationToken ct = default)
    {
        var exe = RelayPaths.ServerExe(pin.Version);
        if (File.Exists(exe))
        {
            return exe;
        }

        Directory.CreateDirectory(RelayPaths.Downloads);
        var zip = Path.Combine(RelayPaths.Downloads, Path.GetFileName(new Uri(pin.Url).LocalPath));
        if (File.Exists(zip) && !await MatchesAsync(zip, pin.Sha256, ct))
        {
            File.Delete(zip);
        }
        if (!File.Exists(zip))
        {
            var partial = zip + ".partial";
            await using (var source = await http.GetStreamAsync(pin.Url, ct))
            await using (var target = File.Create(partial))
            {
                await source.CopyToAsync(target, ct);
            }
            File.Move(partial, zip, overwrite: true);
        }

        await VerifyAsync(zip, pin.Sha256, ct);
        Extract(zip, pin.ExeEntry, exe);
        return exe;
    }

    /// <summary>Throws (and deletes the file) when <paramref name="path"/>'s SHA-256 isn't <paramref name="expectedSha256"/>.</summary>
    public static async Task VerifyAsync(string path, string expectedSha256, CancellationToken ct = default)
    {
        if (await MatchesAsync(path, expectedSha256, ct))
        {
            return;
        }
        var actual = await HashAsync(path, ct);
        File.Delete(path);
        throw new InvalidDataException(
            $"Refused {Path.GetFileName(path)}: its SHA-256 is {actual}, but the pinned one is {expectedSha256.ToLowerInvariant()}. " +
            "The download was deleted and nothing was installed.");
    }

    private static async Task<bool> MatchesAsync(string path, string expectedSha256, CancellationToken ct) =>
        string.Equals(await HashAsync(path, ct), expectedSha256.Trim(), StringComparison.OrdinalIgnoreCase);

    private static async Task<string> HashAsync(string path, CancellationToken ct)
    {
        await using var stream = File.OpenRead(path);
        return Convert.ToHexStringLower(await SHA256.HashDataAsync(stream, ct));
    }

    private static void Extract(string zip, string entryName, string exe)
    {
        using var archive = ZipFile.OpenRead(zip);
        var entry = archive.GetEntry(entryName)
            ?? throw new InvalidDataException($"{Path.GetFileName(zip)} has no {entryName}.");
        Directory.CreateDirectory(Path.GetDirectoryName(exe)!);
        var partial = exe + ".partial";
        entry.ExtractToFile(partial, overwrite: true);
        File.Move(partial, exe, overwrite: true);
    }
}
