using System.Text.Json;
using EnergyReport.Contracts;
using EnergyReport.Messaging;
using EnergyReport.Orchestrator.Data;
using Microsoft.EntityFrameworkCore;

namespace EnergyReport.Orchestrator.Handlers;

public class ReportCancellationRequestedHandler : ReportEventHandlerBase
{
    private static readonly ReportStatus[] Cancellable = [ReportStatus.PENDING, ReportStatus.ACCEPTED];

    public ReportCancellationRequestedHandler(OrchestratorDbContext db, IKafkaProducer producer, TimeProvider timeProvider)
        : base(db, producer, timeProvider)
    {
    }

    public override string EventType => EventTypes.ReportCancellationRequested;

    public override async Task HandleAsync(EventMetadata metadata, JsonElement payload, CancellationToken ct)
    {
        var e = Deserialize<ReportCancellationRequested>(payload);

        var before = await Db.Reports.AsNoTracking()
            .Where(r => r.ReportId == e.ReportId)
            .Select(r => (ReportStatus?)r.Status)
            .FirstOrDefaultAsync(ct);

        var transition = await TryTransitionAsync(e.ReportId, Cancellable, ReportStatus.CANCELLED, ct);

        var details = transition.IsApplied
            ? $"Cancelled (was {before})"
            : $"Cancellation rejected (status {transition.CurrentStatusText})";
        await WriteAuditAsync(e.ReportId, metadata, details, ct);
    }
}
