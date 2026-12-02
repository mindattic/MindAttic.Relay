namespace MindAttic.Relay.Client;

/// <summary>
/// The dead-letter stream (design section 8, rule 5): a message whose handler failed every delivery is republished
/// here with its original headers, payload and these extra headers, then terminated on its own stream.
/// </summary>
public static class RelayDeadLetters
{
    /// <summary>The dead-letter stream's name.</summary>
    public const string Stream = "RELAY_DEAD";

    /// <summary>The first token of every dead-letter subject.</summary>
    public const string SubjectPrefix = "relay.dead";

    /// <summary>Why the message was dead-lettered.</summary>
    public const string ReasonHeader = "Relay-Dead-Reason";

    /// <summary>The subject it was published on.</summary>
    public const string SubjectHeader = "Relay-Dead-Subject";

    /// <summary>The stream it was read from.</summary>
    public const string StreamHeader = "Relay-Dead-Stream";

    /// <summary>The durable consumer that gave up on it.</summary>
    public const string ConsumerHeader = "Relay-Dead-Consumer";

    /// <summary>How many times it was delivered.</summary>
    public const string DeliveriesHeader = "Relay-Dead-Deliveries";

    /// <summary>The subject a message dead-lettered by <paramref name="durable"/> on <paramref name="stream"/> goes to.</summary>
    public static string Subject(string stream, string durable) => $"{SubjectPrefix}.{stream}.{durable}";
}
