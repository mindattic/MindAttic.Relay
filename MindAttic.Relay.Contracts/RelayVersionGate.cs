using System.Collections.Concurrent;
using NATS.Client.Core;

namespace MindAttic.Relay.Contracts;

/// <summary>What a consumer does with a message, by its envelope.</summary>
public enum RelayVerdict
{
    /// <summary>A known type at a version this consumer understands: handle it.</summary>
    Accept,

    /// <summary>A <see cref="RelayHeaders.Type"/> this consumer doesn't know: skip it.</summary>
    UnknownType,

    /// <summary>A <see cref="RelayHeaders.Version"/> newer than this consumer understands: skip it.</summary>
    NewerVersion,

    /// <summary>The envelope headers are missing or unreadable: skip it.</summary>
    Malformed,
}

/// <summary>
/// The versioning rule of design section 9: a consumer skips a <see cref="RelayHeaders.Type"/> it doesn't know and a
/// <see cref="RelayHeaders.Version"/> newer than it understands, and counts each skip. Thread-safe.
/// </summary>
public sealed class RelayVersionGate
{
    private readonly ConcurrentDictionary<string, int> _known = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<(RelayVerdict Verdict, string Type), long> _skips = new();

    /// <summary>Declares that this consumer understands <paramref name="type"/> up to <paramref name="maxVersion"/>.</summary>
    public RelayVersionGate Know(string type, int maxVersion)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(type);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxVersion, 1);
        _known[type] = maxVersion;
        return this;
    }

    /// <summary>The verdict for an envelope; a skip is counted.</summary>
    public RelayVerdict Check(RelayEnvelope envelope)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        var verdict = !_known.TryGetValue(envelope.Type, out var max) ? RelayVerdict.UnknownType
            : envelope.Version > max ? RelayVerdict.NewerVersion
            : RelayVerdict.Accept;
        if (verdict != RelayVerdict.Accept)
        {
            Count(verdict, envelope.Type);
        }

        return verdict;
    }

    /// <summary>
    /// Reads the envelope from <paramref name="headers"/> and gives its verdict; <paramref name="envelope"/> is null
    /// when the headers are <see cref="RelayVerdict.Malformed"/>. A skip is counted.
    /// </summary>
    public RelayVerdict Check(NatsHeaders? headers, out RelayEnvelope? envelope)
    {
        if (RelayEnvelope.TryRead(headers, out envelope, out _))
        {
            return Check(envelope);
        }

        Count(RelayVerdict.Malformed, string.Empty);
        return RelayVerdict.Malformed;
    }

    /// <summary>How many messages were skipped for <paramref name="verdict"/>, across all types.</summary>
    public long Skipped(RelayVerdict verdict) =>
        _skips.Where(pair => pair.Key.Verdict == verdict).Sum(pair => pair.Value);

    /// <summary>How many messages of <paramref name="type"/> were skipped for <paramref name="verdict"/>.</summary>
    public long Skipped(RelayVerdict verdict, string type) =>
        _skips.TryGetValue((verdict, type), out var count) ? count : 0;

    /// <summary>How many messages were skipped for any reason.</summary>
    public long SkippedTotal => _skips.Values.Sum();

    private void Count(RelayVerdict verdict, string type) =>
        _skips.AddOrUpdate((verdict, type), 1, static (_, count) => count + 1);
}
