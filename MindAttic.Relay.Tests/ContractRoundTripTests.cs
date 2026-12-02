using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;
using MindAttic.Relay.Contracts.Orch;
using MindAttic.Relay.Contracts.Relay;
using MindAttic.Relay.Contracts.Tix;
using NUnit.Framework;

namespace MindAttic.Relay.Tests;

public class ContractRoundTripTests
{
    private static T RoundTrip<T>(T message) where T : IMessage<T>, new()
    {
        var parser = new MessageParser<T>(() => new T());
        return parser.ParseFrom(message.ToByteArray());
    }

    [Test]
    public void TicketChanged_round_trips_every_field()
    {
        var sent = new TicketChanged
        {
            Id = "M.RLY-T49",
            Event = "claimed",
            Repo = "MindAttic.Relay",
            Summary = "Proto definitions",
            Field = "working",
            OldValue = "",
            NewValue = "someone@example.com",
            Login = "someone@example.com",
            Session = "929ccc5a-6fec-45f6-bb22-62f5686ea1e2",
            Seq = 4211,
            At = Timestamp.FromDateTime(new DateTime(2026, 12, 1, 22, 45, 15, DateTimeKind.Utc)),
            Source = "tickets-db"
        };

        var received = RoundTrip(sent);

        Assert.That(received, Is.EqualTo(sent));
        Assert.That(received.At.ToDateTime(), Is.EqualTo(new DateTime(2026, 12, 1, 22, 45, 15, DateTimeKind.Utc)));
    }

    [Test]
    public void TicketChanged_keeps_unset_optionals_unset_and_empty_ones_set()
    {
        var received = RoundTrip(new TicketChanged { Id = "M.RLY-T49", Event = "closed", OldValue = "", Source = "orchestrator" });

        Assert.That(received.HasRepo, Is.False);
        Assert.That(received.HasSeq, Is.False);
        Assert.That(received.HasOldValue, Is.True);
        Assert.That(received.At, Is.Null);
    }

    [Test]
    public void OpenTicket_request_and_reply_round_trip()
    {
        var request = new OpenTicketRequest { Id = "M.RLY-T49" };
        var reply = new OpenTicketReply
        {
            Result = new CommandResult { Status = CommandStatus.NotFound, Message = "Ticket M.RLY-T49 doesn't exist" }
        };

        Assert.That(RoundTrip(request), Is.EqualTo(request));
        Assert.That(RoundTrip(reply), Is.EqualTo(reply));
        Assert.That(RoundTrip(reply).Result.Status, Is.EqualTo(CommandStatus.NotFound));
    }

    [Test]
    public void ShowWorker_request_and_reply_round_trip()
    {
        var request = new ShowWorkerRequest { Id = "M.RLY-T49", Login = "someone@example.com" };
        var reply = new ShowWorkerReply
        {
            Result = new CommandResult { Status = CommandStatus.Done },
            Login = "someone@example.com",
            Session = "929ccc5a-6fec-45f6-bb22-62f5686ea1e2"
        };

        var receivedRequest = RoundTrip(request);

        Assert.That(receivedRequest, Is.EqualTo(request));
        Assert.That(receivedRequest.HasSession, Is.False);
        Assert.That(RoundTrip(reply), Is.EqualTo(reply));
    }

    [Test]
    public void An_empty_payload_parses_to_defaults()
    {
        var received = OpenTicketReply.Parser.ParseFrom(ByteString.Empty);

        Assert.That(received.Result, Is.Null);
        Assert.That(new CommandResult().Status, Is.EqualTo(CommandStatus.Unspecified));
    }
}
