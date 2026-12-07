namespace EnergyReport.Messaging;

public enum OutboxStatus
{
    PENDING = 0,
    SENT = 1,
    FAILED = 2
}

public class OutboxMessage
{
    public Guid OutboxId { get; set; }

    public string Topic { get; set; } = default!;

    public string Key { get; set; } = default!;

    public string Payload { get; set; } = default!;

    public OutboxStatus Status { get; set; } = OutboxStatus.PENDING;

    public int AttemptCount { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? NextAttemptAt { get; set; }

    public DateTimeOffset? SentAt { get; set; }

    public string? Error { get; set; }
}
