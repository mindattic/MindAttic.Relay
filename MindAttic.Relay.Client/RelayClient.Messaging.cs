using Google.Protobuf;
using Microsoft.Extensions.Logging;
using MindAttic.Relay.Contracts;
using NATS.Client.Core;
using NATS.Client.JetStream;
using NATS.Client.JetStream.Models;

namespace MindAttic.Relay.Client;

public sealed partial class RelayClient
{
    /// <summary>The sender written to <see cref="RelayHeaders.Source"/>: the app and this machine.</summary>
    public string Source => $"{AppName}@{Environment.MachineName.ToLowerInvariant()}";

    /// <summary>Creates the stream, or updates it to capture <paramref name="subjects"/>.</summary>
    public async Task EnsureStreamAsync(string stream, IReadOnlyList<string> subjects, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(stream);
        ArgumentNullException.ThrowIfNull(subjects);
        await new NatsJSContext(Connection)
            .CreateOrUpdateStreamAsync(new StreamConfig(stream, [.. subjects]), cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Publishes <paramref name="message"/> to JetStream on <paramref name="subject"/> with a new envelope from
    /// <see cref="Source"/>; the envelope's id is the <see cref="RelayHeaders.MsgId"/> JetStream deduplicates on.
    /// </summary>
    public Task<PubAckResponse> PublishAsync(
        string subject, string type, int version, IMessage message, string? correlation = null,
        CancellationToken cancellationToken = default) =>
        PublishAsync(subject, message, RelayEnvelope.Create(type, version, Source, correlation), cancellationToken);

    /// <summary>
    /// Publishes <paramref name="message"/> to JetStream on <paramref name="subject"/> under <paramref name="envelope"/>.
    /// Publishing the same envelope again within the stream's duplicate window stores nothing new.
    /// </summary>
    public async Task<PubAckResponse> PublishAsync(
        string subject, IMessage message, RelayEnvelope envelope, CancellationToken cancellationToken = default)
    {
        Subjects.Validate(subject);
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(envelope);

        var ack = await new NatsJSContext(Connection).PublishAsync(
            subject, message.ToByteArray(), headers: envelope.ToHeaders(), cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        ack.EnsureSuccess();
        return ack;
    }

    /// <summary>
    /// Reads <paramref name="stream"/> through the durable consumer <paramref name="durable"/>, handing each message on
    /// <paramref name="filterSubject"/> to <paramref name="handler"/> and acking only after it returns. A failed handler
    /// gets the message again after <see cref="RelaySubscribeOptions.RetryDelay"/>, up to
    /// <see cref="RelaySubscribeOptions.MaxDeliver"/> times; then the message goes to <see cref="RelayDeadLetters"/>.
    /// Returns at once: the consumer is set up in the background and set up again whenever the relay comes back.
    /// </summary>
    public Task<RelaySubscription> SubscribeAsync(
        string stream, string durable, string filterSubject, Func<RelayMessage, CancellationToken, Task> handler,
        RelaySubscribeOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(stream);
        ArgumentException.ThrowIfNullOrWhiteSpace(durable);
        ArgumentException.ThrowIfNullOrWhiteSpace(filterSubject);
        ArgumentNullException.ThrowIfNull(handler);
        options ??= new RelaySubscribeOptions();
        ArgumentOutOfRangeException.ThrowIfLessThan(options.MaxDeliver, 1);

        var subscription = new RelaySubscription(stream, durable, CancellationTokenSource.CreateLinkedTokenSource(_stopping.Token));
        var config = new ConsumerConfig(durable)
        {
            FilterSubject = filterSubject,
            AckPolicy = ConsumerConfigAckPolicy.Explicit,
            AckWait = options.AckWait,
            MaxDeliver = options.MaxDeliver + 1,
        };
        subscription.Run(token => ConsumeLoopAsync(subscription, config, handler, options, token));
        return Task.FromResult(subscription);
    }

    private async Task ConsumeLoopAsync(
        RelaySubscription subscription, ConsumerConfig config, Func<RelayMessage, CancellationToken, Task> handler,
        RelaySubscribeOptions options, CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                var js = new NatsJSContext(Connection);
                await js.CreateOrUpdateStreamAsync(
                    new StreamConfig(RelayDeadLetters.Stream, [$"{RelayDeadLetters.SubjectPrefix}.>"]), token).ConfigureAwait(false);
                var consumer = await js.CreateOrUpdateConsumerAsync(subscription.Stream, config, token).ConfigureAwait(false);
                subscription.MarkReady();
                await foreach (var msg in consumer.ConsumeAsync<byte[]>(cancellationToken: token).ConfigureAwait(false))
                {
                    await HandleAsync(js, subscription, msg, handler, options, token).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Relay consumer {Durable} on {Stream} for {App} failed; setting it up again in {Wait}",
                    subscription.Durable, subscription.Stream, AppName, options.ReconnectWait);
            }

            try
            {
                await Task.Delay(options.ReconnectWait, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private async Task HandleAsync(
        NatsJSContext js, RelaySubscription subscription, INatsJSMsg<byte[]> msg,
        Func<RelayMessage, CancellationToken, Task> handler, RelaySubscribeOptions options, CancellationToken token)
    {
        var delivery = (long)(msg.Metadata?.NumDelivered ?? 1);
        if (!RelayEnvelope.TryRead(msg.Headers, out var envelope, out var error))
        {
            options.Gate?.Check(msg.Headers, out _);
            await DeadLetterAsync(js, subscription, msg, $"Not a Relay envelope: {error}.", delivery, token).ConfigureAwait(false);
            return;
        }

        if (delivery > options.MaxDeliver)
        {
            await DeadLetterAsync(js, subscription, msg, $"Not acked within {options.MaxDeliver} deliveries.", delivery, token)
                .ConfigureAwait(false);
            return;
        }

        if (options.Gate is { } gate && gate.Check(envelope) != RelayVerdict.Accept
            || options.Processed is { } seen && await seen.IsProcessedAsync(envelope.MessageId, token).ConfigureAwait(false))
        {
            await msg.AckAsync(cancellationToken: token).ConfigureAwait(false);
            return;
        }

        try
        {
            await handler(new RelayMessage(msg.Subject, envelope, msg.Data ?? [], delivery), token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            return;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Relay handler for {Type} {Id} failed on delivery {Delivery} of {Max}",
                envelope.Type, envelope.MessageId, delivery, options.MaxDeliver);
            if (delivery >= options.MaxDeliver)
            {
                await DeadLetterAsync(js, subscription, msg, $"{ex.GetType().Name}: {ex.Message}", delivery, token).ConfigureAwait(false);
            }
            else
            {
                await msg.NakAsync(delay: options.RetryDelay, cancellationToken: token).ConfigureAwait(false);
            }

            return;
        }

        if (options.Processed is { } processed)
        {
            await processed.MarkProcessedAsync(envelope.MessageId, token).ConfigureAwait(false);
        }

        await msg.AckAsync(cancellationToken: token).ConfigureAwait(false);
    }

    private async Task DeadLetterAsync(
        NatsJSContext js, RelaySubscription subscription, INatsJSMsg<byte[]> msg, string reason, long delivery,
        CancellationToken token)
    {
        var headers = new NatsHeaders();
        if (msg.Headers is not null)
        {
            foreach (var (name, values) in msg.Headers)
            {
                headers[name] = values;
            }
        }

        headers[RelayDeadLetters.ReasonHeader] = reason.ReplaceLineEndings(" ");
        headers[RelayDeadLetters.SubjectHeader] = msg.Subject;
        headers[RelayDeadLetters.StreamHeader] = subscription.Stream;
        headers[RelayDeadLetters.ConsumerHeader] = subscription.Durable;
        headers[RelayDeadLetters.DeliveriesHeader] = delivery.ToString(System.Globalization.CultureInfo.InvariantCulture);

        var ack = await js.PublishAsync(
            RelayDeadLetters.Subject(subscription.Stream, subscription.Durable), msg.Data ?? [], headers: headers,
            cancellationToken: token).ConfigureAwait(false);
        ack.EnsureSuccess();
        await msg.AckTerminateAsync(cancellationToken: token).ConfigureAwait(false);
        _logger.LogWarning("Relay message on {Subject} dead-lettered by {Durable}: {Reason}", msg.Subject, subscription.Durable, reason);
    }
}
