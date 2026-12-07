using System.Text.Json;
using EnergyReport.Contracts;
using EnergyReport.Messaging;
using EnergyReport.Orchestrator.Data;

namespace EnergyReport.Orchestrator.Handlers;

public class ReportGenerationFailedHandler : ReportEventHandlerBase
{
    private static readonly ReportStatus[] AllowedFrom = [ReportStatus.ACCEPTED, ReportStatus.GENERATED];

    public ReportGenerationFailedHandler(OrchestratorDbContext db, IKafkaProducer producer, TimeProvider timeProvider)
        : base(db, producer, timeProvider)
    {
    }

    public override string EventType => EventTypes.ReportGenerationFailed;

    public override async Task HandleAsync(EventMetadata metadata, JsonElement payload, CancellationToken ct)
    {
        var e = Deserialize<ReportGenerationFailed>(payload);

        var transition = await TryTransitionAsync(e.ReportId, AllowedFrom, ReportStatus.FAILED, ct);

        var details = $"Generation failed (attempt {e.Attempt}): {e.Reason}";
        if (!transition.IsApplied)
            details += $"; status {transition.CurrentStatusText} unchanged";

        await WriteAuditAsync(e.ReportId, metadata, details, ct);
    }
}
