namespace MindAttic.Relay.Client;

/// <summary>How an app connects to the relay. Every value is a setting; the defaults suit the local single-machine bus.</summary>
public sealed class RelayOptions
{
    /// <summary>The app's name on the bus; also the key of its credential in the Vault's relay bucket.</summary>
    public string AppName { get; set; } = "";

    /// <summary>The relay server URL.</summary>
    public string Url { get; set; } = "tls://127.0.0.1:4222";

    /// <summary>The app's NATS .creds text (JWT + seed). When unset it is read from the Vault.</summary>
    public string? Credentials { get; set; }

    /// <summary>The PEM of the CA that signed the relay's TLS certificate. When unset it is read from the Vault.</summary>
    public string? CaCertificatePem { get; set; }

    /// <summary>The shortest wait between connect attempts.</summary>
    public TimeSpan ReconnectWaitMin { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>The longest wait between connect attempts; the backoff grows up to this.</summary>
    public TimeSpan ReconnectWaitMax { get; set; } = TimeSpan.FromSeconds(30);
}
