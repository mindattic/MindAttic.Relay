namespace MindAttic.Relay.Contracts;

/// <summary>
/// The NATS header names every Relay message carries (design section 6), so nothing has to open the payload to
/// route, deduplicate or trace it.
/// </summary>
public static class RelayHeaders
{
    /// <summary>Unique message id (UUIDv7); JetStream drops a duplicate published within the duplicate window.</summary>
    public const string MsgId = "Nats-Msg-Id";

    /// <summary>Contract name, e.g. <c>prose.BookPublished</c>.</summary>
    public const string Type = "Relay-Type";

    /// <summary>Contract major version (integer).</summary>
    public const string Version = "Relay-Version";

    /// <summary>Sending app and machine, e.g. <c>kdp@d7f3</c>.</summary>
    public const string Source = "Relay-Source";

    /// <summary>Id that ties a chain of messages together (a request and everything it caused).</summary>
    public const string Correlation = "Relay-Correlation";

    /// <summary>UTC send time, ISO 8601.</summary>
    public const string Sent = "Relay-Sent";

    /// <summary>All six envelope headers, in table order.</summary>
    public static IReadOnlyList<string> All { get; } = [MsgId, Type, Version, Source, Correlation, Sent];
}
