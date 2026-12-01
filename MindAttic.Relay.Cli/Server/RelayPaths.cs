namespace MindAttic.Relay.Cli.Server;

/// <summary>Where Relay keeps the server, its downloads and the JetStream store: %ProgramData%\MindAttic\Relay.</summary>
internal static class RelayPaths
{
    public static string Root { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "MindAttic", "Relay");

    public static string Downloads => Path.Combine(Root, "downloads");

    public static string JetStream => Path.Combine(Root, "jetstream");

    public static string ServerExe(string version) => Path.Combine(Root, "server", version, "nats-server.exe");
}
