using System.Text.Json;
using EnergyReport.Contracts;
using EnergyReport.Messaging;
using EnergyReport.Orchestrator.Data;

namespace EnergyReport.Orchestrator.Handlers;

public class ReportSentHandler : ReportEventHandlerBase
{
    private static readonly ReportStatus[] AllowedFrom = [ReportStatus.READY, ReportStatus.COMPLETED];

    public ReportSentHandler(OrchestratorDbContext db, IKafkaProducer producer, TimeProvider timeProvider)
        : base(db, producer, timeProvider)
    {
    }

    public override string EventType => EventTypes.ReportSent;

    public override async Task HandleAsync(EventMetadata metadata, JsonElement payload, CancellationToken ct)
    {
        var e = Deserialize<ReportSent>(payload);

        var transition = await TryTransitionAsync(e.ReportId, AllowedFrom, ReportStatus.COMPLETED, ct);

        var details = $"Sent to {e.Email} at {e.SentAt:O}";
        if (!transition.IsApplied)
            details += $"; status {transition.CurrentStatusText} unchanged";

        await WriteAuditAsync(e.ReportId, metadata, details, ct);
    }
}
