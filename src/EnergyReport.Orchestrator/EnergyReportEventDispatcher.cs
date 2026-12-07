using System.Text.Json;
using EnergyReport.Contracts;
using EnergyReport.Messaging;
using EnergyReport.Orchestrator.Data;
using EnergyReport.Orchestrator.Handlers;
using Microsoft.Extensions.Logging;

namespace EnergyReport.Orchestrator;

public class EnergyReportEventDispatcher : EventDispatcherBase
{
    private readonly OrchestratorDbContext _orchestratorDb;
    private readonly OutboxDbContext _outboxDb;
    private readonly IEventDeduplicationStore _deduplicationStore;
    private readonly IReadOnlyDictionary<string, IReportEventHandler> _handlers;

    public EnergyReportEventDispatcher(
        OrchestratorDbContext orchestratorDb,
        OutboxDbContext outboxDb,
        IEventDeduplicationStore deduplicationStore,
        IEnumerable<IReportEventHandler> handlers,
        ILogger<EnergyReportEventDispatcher> logger)
        : base(deduplicationStore, logger)
    {
        _orchestratorDb = orchestratorDb;
        _outboxDb = outboxDb;
        _deduplicationStore = deduplicationStore;
        _handlers = handlers.ToDictionary(h => h.EventType);
    }

    protected override bool Handles(string eventType) => _handlers.ContainsKey(eventType);

    protected override async Task HandleAsync(
        EventMetadata metadata,
        JsonElement payload,
        CancellationToken ct)
    {
        await using var transaction = await SharedTransaction.BeginAsync([_outboxDb, _orchestratorDb], ct);

        await _handlers[metadata.EventType].HandleAsync(metadata, payload, ct);
        await _deduplicationStore.MarkProcessedAsync(metadata.EventId, ct);
        await transaction.CommitAsync(ct);

        Logger.EventProcessed(metadata.EventType, metadata.EventId);
    }
}
