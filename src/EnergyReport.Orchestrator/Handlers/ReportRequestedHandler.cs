using System.Text.Json;
using EnergyReport.Contracts;
using EnergyReport.Messaging;
using EnergyReport.Orchestrator.Data;

namespace EnergyReport.Orchestrator.Handlers;

public class ReportRequestedHandler : ReportEventHandlerBase
{
    private static readonly ReportStatus[] AllowedFrom = [ReportStatus.PENDING];

    public ReportRequestedHandler(OrchestratorDbContext db, IKafkaProducer producer, TimeProvider timeProvider)
        : base(db, producer, timeProvider)
    {
    }

    public override string EventType => EventTypes.ReportRequested;

    public override async Task HandleAsync(
        EventMetadata metadata,
        JsonElement payload,
        CancellationToken ct)
    {
        var e = Deserialize<ReportRequested>(payload);

        var validationError = Validate(e);
        var target = validationError is null ? ReportStatus.ACCEPTED : ReportStatus.FAILED;

        var transition = await TryTransitionAsync(e.ReportId, AllowedFrom, target, ct);
        if (!transition.IsApplied)
        {
            await WriteAuditAsync(e.ReportId, metadata, $"Ignored: report is {transition.CurrentStatusText}", ct);
            return;
        }

        if (validationError is not null)
        {
            await WriteAuditAsync(e.ReportId, metadata, $"Rejected: {validationError}", ct);
            return;
        }

        await WriteAuditAsync(e.ReportId, metadata,
            $"Accepted: {e.MeteringPoints.Count} metering point(s), {e.DateFrom:O}..{e.DateTo:O}, format {e.Format}", ct);
        await PublishAsync(e.ReportId, metadata, EventTypes.ReportAccepted,
            new ReportAccepted(e.ReportId, e.Email, e.DateFrom, e.DateTo, e.MeteringPoints, e.Format), ct);
    }

    private static string? Validate(ReportRequested e)
    {
        if (string.IsNullOrWhiteSpace(e.Email)) return "email is required";
        if (e.MeteringPoints.Count == 0) return "at least one metering point is required";
        if (e.DateFrom > e.DateTo) return "dateFrom must not be after dateTo";
        return null;
    }
}
