namespace EnergyReport.Messaging;

public interface IOutboxRepository
{
    Task SaveAsync(OutboxMessage message, CancellationToken ct = default);

    Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(int batchSize, CancellationToken ct = default);

    Task MarkSentAsync(Guid outboxId, CancellationToken ct = default);

    Task MarkFailedAsync(Guid outboxId, string error, CancellationToken ct = default);

    Task RescheduleAsync(Guid outboxId, DateTimeOffset nextAttemptAt, string error, CancellationToken ct = default);
}
