using System.Text.Json;
using EnergyReport.Contracts;
using EnergyReport.Messaging;
using EnergyReport.Orchestrator.Data;
using Microsoft.EntityFrameworkCore;

namespace EnergyReport.Orchestrator.Handlers;

public class ReportGeneratedHandler : ReportEventHandlerBase
{
    private static readonly ReportStatus[] AllowedFrom = [ReportStatus.ACCEPTED, ReportStatus.GENERATED];

    public ReportGeneratedHandler(OrchestratorDbContext db, IKafkaProducer producer, TimeProvider timeProvider)
        : base(db, producer, timeProvider)
    {
    }

    public override string EventType => EventTypes.ReportGenerated;

    public override async Task HandleAsync(EventMetadata metadata, JsonElement payload, CancellationToken ct)
    {
        var e = Deserialize<ReportGenerated>(payload);

        var transition = await TryTransitionAsync(e.ReportId, AllowedFrom, ReportStatus.READY, ct, s =>
        {
            s.SetProperty(r => r.BlobUrl, e.BlobUrl);
            if (e.BlobUrlExpiresAt is not null)
                s.SetProperty(r => r.BlobUrlExpiresAt, e.BlobUrlExpiresAt);
        });

        if (!transition.IsApplied)
        {
            await WriteAuditAsync(e.ReportId, metadata, $"Ignored: report is {transition.CurrentStatusText}", ct);
            return;
        }

        var expiresAt = e.BlobUrlExpiresAt ?? await Db.Reports.AsNoTracking()
            .Where(r => r.ReportId == e.ReportId)
            .Select(r => r.BlobUrlExpiresAt)
            .FirstOrDefaultAsync(ct);

        await WriteAuditAsync(e.ReportId, metadata, $"Generated: blobUrl {e.BlobUrl}", ct);
        await PublishAsync(e.ReportId, metadata, EventTypes.ReportReady,
            new ReportReady(e.ReportId, e.Email, e.DateFrom, e.DateTo, e.MeteringPoints, e.Format, e.BlobUrl,
                expiresAt), ct);
    }
}
