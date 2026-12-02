using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using NATS.Client.Core;

namespace MindAttic.Relay.Contracts;

/// <summary>
/// The envelope of a Relay message (design section 6), carried in its NATS headers.
/// </summary>
/// <param name="MessageId">Unique id (UUIDv7), written as <see cref="RelayHeaders.MsgId"/>.</param>
/// <param name="Type">Contract name, e.g. <c>prose.BookPublished</c>.</param>
/// <param name="Version">Contract major version, 1 or more.</param>
/// <param name="Source">Sending app and machine, e.g. <c>kdp@d7f3</c>.</param>
/// <param name="Correlation">Id that ties a chain of messages together.</param>
/// <param name="Sent">When the message was sent, UTC.</param>
public sealed record RelayEnvelope(
    string MessageId,
    string Type,
    int Version,
    string Source,
    string Correlation,
    DateTimeOffset Sent)
{
    private const string SentFormat = "yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'";

    /// <summary>
    /// A new envelope with a fresh UUIDv7 id, sent now. Without a <paramref name="correlation"/> the message starts
    /// its own chain, so its correlation is its own id.
    /// </summary>
    public static RelayEnvelope Create(
        string type, int version, string source, string? correlation = null, TimeProvider? time = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(type);
        ArgumentException.ThrowIfNullOrWhiteSpace(source);
        ArgumentOutOfRangeException.ThrowIfLessThan(version, 1);

        var sent = (time ?? TimeProvider.System).GetUtcNow();
        var id = Guid.CreateVersion7(sent).ToString();
        return new RelayEnvelope(id, type, version, source, string.IsNullOrWhiteSpace(correlation) ? id : correlation, sent);
    }

    /// <summary>A reply or follow-on message from <paramref name="source"/> in the same chain as this one.</summary>
    public RelayEnvelope Follow(string type, int version, string source, TimeProvider? time = null) =>
        Create(type, version, source, Correlation, time);

    /// <summary>Writes the six envelope headers, replacing any already there.</summary>
    public void WriteTo(NatsHeaders headers)
    {
        ArgumentNullException.ThrowIfNull(headers);
        headers[RelayHeaders.MsgId] = MessageId;
        headers[RelayHeaders.Type] = Type;
        headers[RelayHeaders.Version] = Version.ToString(CultureInfo.InvariantCulture);
        headers[RelayHeaders.Source] = Source;
        headers[RelayHeaders.Correlation] = Correlation;
        headers[RelayHeaders.Sent] = Sent.UtcDateTime.ToString(SentFormat, CultureInfo.InvariantCulture);
    }

    /// <summary>New NATS headers holding this envelope.</summary>
    public NatsHeaders ToHeaders()
    {
        var headers = new NatsHeaders();
        WriteTo(headers);
        return headers;
    }

    /// <summary>
    /// Reads the envelope from a message's headers; false when a header is missing, empty or not parseable
    /// (<paramref name="error"/> says which).
    /// </summary>
    public static bool TryRead(
        NatsHeaders? headers, [NotNullWhen(true)] out RelayEnvelope? envelope, [NotNullWhen(false)] out string? error)
    {
        envelope = null;
        if (headers is null)
        {
            error = "the message has no headers";
            return false;
        }

        if (!TryGet(headers, RelayHeaders.MsgId, out var id, out error)
            || !TryGet(headers, RelayHeaders.Type, out var type, out error)
            || !TryGet(headers, RelayHeaders.Version, out var versionText, out error)
            || !TryGet(headers, RelayHeaders.Source, out var source, out error)
            || !TryGet(headers, RelayHeaders.Correlation, out var correlation, out error)
            || !TryGet(headers, RelayHeaders.Sent, out var sentText, out error))
        {
            return false;
        }

        if (!int.TryParse(versionText, NumberStyles.None, CultureInfo.InvariantCulture, out var version) || version < 1)
        {
            error = $"{RelayHeaders.Version} '{versionText}' is not a positive integer";
            return false;
        }

        if (!DateTimeOffset.TryParse(sentText, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var sent))
        {
            error = $"{RelayHeaders.Sent} '{sentText}' is not an ISO 8601 timestamp";
            return false;
        }

        envelope = new RelayEnvelope(id, type, version, source, correlation, sent.ToUniversalTime());
        return true;
    }

    /// <summary>Reads the envelope from a message's headers.</summary>
    /// <exception cref="FormatException">A header is missing, empty or not parseable.</exception>
    public static RelayEnvelope Read(NatsHeaders? headers) =>
        TryRead(headers, out var envelope, out var error) ? envelope : throw new FormatException($"Not a Relay envelope: {error}.");

    private static bool TryGet(
        NatsHeaders headers, string name, [NotNullWhen(true)] out string? value, [NotNullWhen(false)] out string? error)
    {
        if (headers.TryGetValue(name, out var values) && values.Count > 0 && !string.IsNullOrWhiteSpace(values[^1]))
        {
            value = values[^1]!.Trim();
            error = null;
            return true;
        }

        value = null;
        error = $"{name} is missing";
        return false;
    }
}
