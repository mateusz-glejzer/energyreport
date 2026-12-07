using Microsoft.EntityFrameworkCore;

namespace EnergyReport.Messaging;

public class EfEventDeduplicationStore : IEventDeduplicationStore
{
    private readonly OutboxDbContext _db;
    private readonly TimeProvider _timeProvider;

    public EfEventDeduplicationStore(OutboxDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    public Task<bool> IsProcessedAsync(Guid eventId, CancellationToken ct = default)
        => _db.ProcessedEvents.AnyAsync(e => e.EventId == eventId, ct);

    public async Task MarkProcessedAsync(Guid eventId, CancellationToken ct = default)
    {
        if (await _db.ProcessedEvents.AnyAsync(e => e.EventId == eventId, ct))
            return;

        await _db.ProcessedEvents.AddAsync(
            new ProcessedEvent { EventId = eventId, ProcessedAt = _timeProvider.GetUtcNow() }, ct);
        await _db.SaveChangesAsync(ct);
    }
}
