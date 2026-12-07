using System.Text.Json;
using EnergyReport.Contracts;
using Microsoft.Extensions.Logging;

namespace EnergyReport.Messaging;

public abstract class EventDispatcherBase : IEventDispatcher
{
    private readonly IEventDeduplicationStore _deduplicationStore;

    protected EventDispatcherBase(IEventDeduplicationStore deduplicationStore, ILogger logger)
    {
        _deduplicationStore = deduplicationStore;
        Logger = logger;
    }

    protected ILogger Logger { get; }

    public async Task DispatchAsync(string envelopeJson, CancellationToken ct = default)
    {
        EventEnvelope<JsonElement>? envelope;
        try
        {
            envelope = JsonSerializer.Deserialize<EventEnvelope<JsonElement>>(envelopeJson, MessagingJson.Options);
        }
        catch (JsonException ex)
        {
            Logger.EnvelopeMalformed(ex);
            return;
        }

        if (envelope?.Metadata is null)
        {
            Logger.EnvelopeWithoutMetadata();
            return;
        }

        var metadata = envelope.Metadata;

        if (!Handles(metadata.EventType))
        {
            Logger.EventNotHandled(metadata.EventType, metadata.EventId);
            return;
        }

        if (await _deduplicationStore.IsProcessedAsync(metadata.EventId, ct))
        {
            Logger.DuplicateEventSkipped(metadata.EventType, metadata.EventId);
            return;
        }

        await HandleAsync(metadata, envelope.Payload, ct);
    }

    protected abstract bool Handles(string eventType);

    protected abstract Task HandleAsync(EventMetadata metadata, JsonElement payload, CancellationToken ct);
}
