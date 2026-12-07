namespace EnergyReport.Messaging;

public interface IEventDeduplicationStore
{
    Task<bool> IsProcessedAsync(Guid eventId, CancellationToken ct = default);
    Task MarkProcessedAsync(Guid eventId, CancellationToken ct = default);
}
