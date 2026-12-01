namespace MindAttic.Relay.Cli.Server;

/// <summary>Where Relay keeps the server, its downloads and the JetStream store: %ProgramData%\MindAttic\Relay.</summary>
internal static class RelayPaths
{
    public static string Root { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "MindAttic", "Relay");

    public static string Downloads => Path.Combine(Root, "downloads");

    public static string JetStream => Path.Combine(Root, "jetstream");

    public static string ServerExe(string version) => Path.Combine(Root, "server", version, "nats-server.exe");

    /// <summary>The generated nats-server config the service runs with.</summary>
    public static string ConfigFile => Path.Combine(Root, "config", "nats-server.conf");

    /// <summary>Private keys, NKey seeds and credentials: readable by SYSTEM and Administrators only.</summary>
    public static string Secrets => Path.Combine(Root, "secrets");

    /// <summary>The local CA's and the server's certificates and private keys.</summary>
    public static string Pki => Path.Combine(Secrets, "pki");

    /// <summary>Operator and account NKey seeds and their signed JWTs.</summary>
    public static string NKeys => Path.Combine(Secrets, "nkeys");

    /// <summary>User .creds files (JWT + seed) that clients connect with.</summary>
    public static string Creds => Path.Combine(Secrets, "creds");
}
