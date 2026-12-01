using System.Text.Json;

namespace MindAttic.Relay.Cli.Server;

/// <summary>The nats-server release this repo pins (RLY-LAW-9), read from the embedded nats-server.pin.json.</summary>
internal sealed record ServerPin(string Version, string Url, string Sha256, string ExeEntry)
{
    private const string ResourceName = "nats-server.pin.json";

    public static ServerPin Load()
    {
        using var stream = typeof(ServerPin).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The embedded {ResourceName} is missing from relay.exe.");
        var pin = JsonSerializer.Deserialize<ServerPin>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException($"{ResourceName} is empty.");
        if (string.IsNullOrWhiteSpace(pin.Version) || string.IsNullOrWhiteSpace(pin.Url)
            || string.IsNullOrWhiteSpace(pin.Sha256) || string.IsNullOrWhiteSpace(pin.ExeEntry))
        {
            throw new InvalidOperationException($"{ResourceName} needs version, url, sha256 and exeEntry.");
        }
        return pin;
    }
}
