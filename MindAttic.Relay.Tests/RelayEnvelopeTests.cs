using MindAttic.Relay.Contracts;
using NATS.Client.Core;
using NUnit.Framework;

namespace MindAttic.Relay.Tests;

public class RelayEnvelopeTests
{
    [Test]
    public void The_six_header_names_match_the_design()
    {
        Assert.That(RelayHeaders.All, Is.EqualTo(new[]
        {
            "Nats-Msg-Id", "Relay-Type", "Relay-Version", "Relay-Source", "Relay-Correlation", "Relay-Sent",
        }));
    }

    [Test]
    public void An_envelope_round_trips_through_nats_headers()
    {
        var sent = new DateTimeOffset(2026, 12, 1, 8, 30, 15, 123, TimeSpan.Zero);
        var envelope = new RelayEnvelope("0193f0c2-0000-7000-8000-000000000001", "prose.BookPublished", 2, "kdp@d7f3", "chain-1", sent);

        var headers = envelope.ToHeaders();

        Assert.That(headers[RelayHeaders.Version].ToString(), Is.EqualTo("2"));
        Assert.That(headers[RelayHeaders.Sent].ToString(), Is.EqualTo("2026-12-01T08:30:15.1230000Z"));
        Assert.That(RelayEnvelope.Read(headers), Is.EqualTo(envelope));
    }

    [Test]
    public void Sent_is_written_in_utc_whatever_the_offset()
    {
        var local = new DateTimeOffset(2026, 12, 1, 3, 0, 0, TimeSpan.FromHours(-5));
        var headers = new RelayEnvelope("id", "a.B", 1, "app@m", "c", local).ToHeaders();

        Assert.That(headers[RelayHeaders.Sent].ToString(), Is.EqualTo("2026-12-01T08:00:00.0000000Z"));
        Assert.That(RelayEnvelope.Read(headers).Sent, Is.EqualTo(local));
    }

    [Test]
    public void Create_gives_a_uuid_v7_that_starts_its_own_chain()
    {
        var envelope = RelayEnvelope.Create("prose.BookPublished", 1, "kdp@d7f3");

        Assert.That(Guid.Parse(envelope.MessageId).Version, Is.EqualTo(7));
        Assert.That(envelope.Correlation, Is.EqualTo(envelope.MessageId));
        Assert.That(envelope.Sent.Offset, Is.EqualTo(TimeSpan.Zero));
    }

    [Test]
    public void A_follow_on_message_keeps_the_chain_with_a_new_id()
    {
        var first = RelayEnvelope.Create("tix.TicketClaimed", 1, "tix@d7f3");
        var next = first.Follow("orch.WorkerStarted", 1, "orch@d7f3");

        Assert.That(next.Correlation, Is.EqualTo(first.Correlation));
        Assert.That(next.MessageId, Is.Not.EqualTo(first.MessageId));
    }

    [TestCase(RelayHeaders.MsgId)]
    [TestCase(RelayHeaders.Type)]
    [TestCase(RelayHeaders.Version)]
    [TestCase(RelayHeaders.Source)]
    [TestCase(RelayHeaders.Correlation)]
    [TestCase(RelayHeaders.Sent)]
    public void A_missing_header_is_not_an_envelope(string missing)
    {
        var headers = RelayEnvelope.Create("a.B", 1, "app@m").ToHeaders();
        headers.Remove(missing);

        Assert.That(RelayEnvelope.TryRead(headers, out var envelope, out var error), Is.False);
        Assert.That(envelope, Is.Null);
        Assert.That(error, Does.Contain(missing));
        Assert.Throws<FormatException>(() => RelayEnvelope.Read(headers));
    }

    [TestCase("0")]
    [TestCase("-1")]
    [TestCase("two")]
    [TestCase("1.5")]
    public void A_version_that_is_not_a_positive_integer_is_refused(string version)
    {
        var headers = RelayEnvelope.Create("a.B", 1, "app@m").ToHeaders();
        headers[RelayHeaders.Version] = version;

        Assert.That(RelayEnvelope.TryRead(headers, out _, out var error), Is.False);
        Assert.That(error, Does.Contain(RelayHeaders.Version));
    }

    [Test]
    public void An_unparseable_sent_time_is_refused()
    {
        var headers = RelayEnvelope.Create("a.B", 1, "app@m").ToHeaders();
        headers[RelayHeaders.Sent] = "yesterday";

        Assert.That(RelayEnvelope.TryRead(headers, out _, out var error), Is.False);
        Assert.That(error, Does.Contain(RelayHeaders.Sent));
    }

    [Test]
    public void No_headers_is_not_an_envelope()
    {
        Assert.That(RelayEnvelope.TryRead(null, out _, out var error), Is.False);
        Assert.That(error, Is.Not.Empty);
    }

    [Test]
    public void The_gate_accepts_known_types_at_or_below_their_version()
    {
        var gate = new RelayVersionGate().Know("prose.BookPublished", 2);

        Assert.That(gate.Check(RelayEnvelope.Create("prose.BookPublished", 1, "kdp@m")), Is.EqualTo(RelayVerdict.Accept));
        Assert.That(gate.Check(RelayEnvelope.Create("prose.BookPublished", 2, "kdp@m")), Is.EqualTo(RelayVerdict.Accept));
        Assert.That(gate.SkippedTotal, Is.Zero);
    }

    [Test]
    public void The_gate_skips_and_counts_a_newer_version()
    {
        var gate = new RelayVersionGate().Know("prose.BookPublished", 1);

        Assert.That(gate.Check(RelayEnvelope.Create("prose.BookPublished", 2, "kdp@m")), Is.EqualTo(RelayVerdict.NewerVersion));
        Assert.That(gate.Skipped(RelayVerdict.NewerVersion, "prose.BookPublished"), Is.EqualTo(1));
    }

    [Test]
    public void The_gate_skips_and_counts_an_unknown_type()
    {
        var gate = new RelayVersionGate().Know("prose.BookPublished", 1);

        gate.Check(RelayEnvelope.Create("kdp.Unheard", 1, "kdp@m"));
        Assert.That(gate.Check(RelayEnvelope.Create("kdp.Unheard", 1, "kdp@m")), Is.EqualTo(RelayVerdict.UnknownType));
        Assert.That(gate.Skipped(RelayVerdict.UnknownType), Is.EqualTo(2));
        Assert.That(gate.SkippedTotal, Is.EqualTo(2));
    }

    [Test]
    public void The_gate_skips_and_counts_malformed_headers()
    {
        var gate = new RelayVersionGate().Know("a.B", 1);
        var headers = new NatsHeaders { [RelayHeaders.Type] = "a.B" };

        Assert.That(gate.Check(headers, out var envelope), Is.EqualTo(RelayVerdict.Malformed));
        Assert.That(envelope, Is.Null);
        Assert.That(gate.Skipped(RelayVerdict.Malformed), Is.EqualTo(1));
    }

    [Test]
    public void The_gate_reads_headers_and_hands_back_the_envelope()
    {
        var gate = new RelayVersionGate().Know("a.B", 1);
        var sent = RelayEnvelope.Create("a.B", 1, "app@m");

        Assert.That(gate.Check(sent.ToHeaders(), out var envelope), Is.EqualTo(RelayVerdict.Accept));
        Assert.That(envelope, Is.EqualTo(sent with { Sent = envelope!.Sent }));
    }
}
