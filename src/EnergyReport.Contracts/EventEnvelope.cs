namespace EnergyReport.Contracts;

public record EventMetadata(
    Guid EventId,
    Guid CorrelationId,
    Guid? CausationId,
    string EventType,
    DateTimeOffset Timestamp,
    string Version)
{
    public const string CurrentVersion = "1.0";

    public static EventMetadata Root(Guid correlationId, string eventType, DateTimeOffset timestamp) =>
        new(Guid.NewGuid(), correlationId, null, eventType, timestamp, CurrentVersion);

    public static EventMetadata CausedBy(EventMetadata cause, string eventType, DateTimeOffset timestamp) =>
        new(Guid.NewGuid(), cause.CorrelationId, cause.EventId, eventType, timestamp, CurrentVersion);
}

public record EventEnvelope<TPayload>(EventMetadata Metadata, TPayload Payload);
