using System.Text.Json;
using EnergyReport.Contracts;
using EnergyReport.Messaging;
using EnergyReport.Orchestrator.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;

namespace EnergyReport.Orchestrator.Handlers;

public abstract class ReportEventHandlerBase : IReportEventHandler
{
    protected ReportEventHandlerBase(OrchestratorDbContext db, IKafkaProducer producer, TimeProvider timeProvider)
    {
        Db = db;
        Producer = producer;
        Time = timeProvider;
    }

    protected OrchestratorDbContext Db { get; }
    protected IKafkaProducer Producer { get; }
    protected TimeProvider Time { get; }

    public abstract string EventType { get; }

    public abstract Task HandleAsync(EventMetadata metadata, JsonElement payload, CancellationToken ct);

    protected static TPayload Deserialize<TPayload>(JsonElement payload) => EventPayload.Deserialize<TPayload>(payload);

    protected async Task WriteAuditAsync(Guid reportId, EventMetadata metadata, string? details, CancellationToken ct)
    {
        Db.AuditEntries.Add(new ReportAuditEntry
        {
            Id = Guid.NewGuid(),
            ReportId = reportId,
            EventType = metadata.EventType,
            CorrelationId = metadata.CorrelationId,
            Details = details,
            OccurredAt = Time.GetUtcNow()
        });
        await Db.SaveChangesAsync(ct);
    }

    protected async Task<Transition> TryTransitionAsync(Guid reportId, IReadOnlyCollection<ReportStatus> from,
        ReportStatus to, CancellationToken ct, Action<UpdateSettersBuilder<Report>>? alsoSet = null)
    {
        var now = Time.GetUtcNow();
        var updated = await Db.Reports
            .Where(r => r.ReportId == reportId && from.Contains(r.Status))
            .ExecuteUpdateAsync(s =>
            {
                s.SetProperty(r => r.Status, to);
                s.SetProperty(r => r.UpdatedAt, now);
                alsoSet?.Invoke(s);
            }, ct);

        if (updated == 1)
            return Transition.Applied;

        var current = await Db.Reports.AsNoTracking()
            .Where(r => r.ReportId == reportId)
            .Select(r => (ReportStatus?)r.Status)
            .FirstOrDefaultAsync(ct);
        return Transition.Rejected(current);
    }

    protected Task PublishAsync<TPayload>(Guid reportId, EventMetadata source, string eventType,
        TPayload payload, CancellationToken ct) =>
        Producer.PublishReportEventAsync(reportId, EventMetadata.CausedBy(source, eventType, Time.GetUtcNow()),
            payload, ct);

    protected readonly record struct Transition(bool IsApplied, ReportStatus? CurrentStatus)
    {
        public static Transition Applied => new(true, null);
        public static Transition Rejected(ReportStatus? current) => new(false, current);

        public string CurrentStatusText => CurrentStatus?.ToString() ?? "unknown";
    }
}
