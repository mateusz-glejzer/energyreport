using Microsoft.EntityFrameworkCore;

namespace EnergyReport.Messaging;

public class EfOutboxRepository : IOutboxRepository
{
    private readonly OutboxDbContext _db;
    private readonly TimeProvider _timeProvider;

    public EfOutboxRepository(OutboxDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    public async Task SaveAsync(OutboxMessage message, CancellationToken ct = default)
    {
        await _db.OutboxMessages.AddAsync(message, ct);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(int batchSize, CancellationToken ct = default)
    {
        var now = _timeProvider.GetUtcNow();

        return await _db.OutboxMessages
            .Where(m => m.Status == OutboxStatus.PENDING && (m.NextAttemptAt == null || m.NextAttemptAt <= now))
            .OrderBy(m => m.CreatedAt)
            .Take(batchSize)
            .ToListAsync(ct);
    }

    public async Task MarkSentAsync(Guid outboxId, CancellationToken ct = default)
    {
        var message = await _db.OutboxMessages.FindAsync([outboxId], ct);
        if (message is null) return;

        message.Status = OutboxStatus.SENT;
        message.SentAt = _timeProvider.GetUtcNow();
        message.NextAttemptAt = null;
        message.Error = null;
        message.AttemptCount++;
        await _db.SaveChangesAsync(ct);
    }

    public async Task MarkFailedAsync(Guid outboxId, string error, CancellationToken ct = default)
    {
        var message = await _db.OutboxMessages.FindAsync([outboxId], ct);
        if (message is null) return;

        message.Status = OutboxStatus.FAILED;
        message.Error = error;
        message.NextAttemptAt = null;
        message.AttemptCount++;
        await _db.SaveChangesAsync(ct);
    }

    public async Task RescheduleAsync(Guid outboxId, DateTimeOffset nextAttemptAt, string error, CancellationToken ct = default)
    {
        var message = await _db.OutboxMessages.FindAsync([outboxId], ct);
        if (message is null) return;

        message.Status = OutboxStatus.PENDING;
        message.Error = error;
        message.AttemptCount++;
        message.NextAttemptAt = nextAttemptAt;
        await _db.SaveChangesAsync(ct);
    }
}
