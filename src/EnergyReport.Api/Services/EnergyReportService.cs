using EnergyReport.Api.Blob;
using EnergyReport.Api.Data;
using EnergyReport.Contracts;
using EnergyReport.Messaging;
using Microsoft.EntityFrameworkCore;

namespace EnergyReport.Api.Services;

public enum DeleteReportOutcome
{
    NotFound,
    Conflict,
    Accepted
}

public enum SendReportOutcome
{
    NotFound,
    Conflict,
    Accepted
}

public enum DownloadReportOutcome
{
    NotFound,
    NotReady,
    Expired,
    Ok
}

public record ReportDownload(DownloadReportOutcome Outcome, ReportFile? File = null);

public class EnergyReportService : IEnergyReportService
{
    private readonly ReportDbContext _reportDb;
    private readonly OutboxDbContext _outboxDb;
    private readonly ReportAuditDbContext _auditDb;
    private readonly IKafkaProducer _producer;
    private readonly TimeProvider _timeProvider;
    private readonly IReportFileReader _fileReader;

    public EnergyReportService(
        ReportDbContext reportDb,
        OutboxDbContext outboxDb,
        ReportAuditDbContext auditDb,
        IKafkaProducer producer,
        TimeProvider timeProvider,
        IReportFileReader fileReader)
    {
        _reportDb = reportDb;
        _outboxDb = outboxDb;
        _auditDb = auditDb;
        _producer = producer;
        _timeProvider = timeProvider;
        _fileReader = fileReader;
    }

    public async Task<Guid> CreateReportAsync(CreateReportRequest request, CancellationToken ct = default)
    {
        var reportId = Guid.NewGuid();
        var now = _timeProvider.GetUtcNow();

        var report = new Report
        {
            ReportId = reportId,
            Email = request.Email,
            DateFrom = request.DateFrom,
            DateTo = request.DateTo,
            MeteringPoints = request.MeteringPoints.ToList(),
            Format = request.Format,
            Status = ReportStatus.PENDING,
            CreatedAt = now,
            UpdatedAt = now
        };

        await using (var transaction = await SharedTransaction.BeginAsync([_reportDb, _outboxDb], ct))
        {
            _reportDb.Reports.Add(report);
            await _reportDb.SaveChangesAsync(ct);

            await _producer.PublishReportEventAsync(reportId,
                EventMetadata.Root(reportId, EventTypes.ReportRequested, now),
                new ReportRequested(reportId, request.Email, request.DateFrom, request.DateTo,
                    request.MeteringPoints, request.Format), ct);

            await transaction.CommitAsync(ct);
        }

        return reportId;
    }

    public async Task<ReportStatusResponse?> GetReportStatusAsync(Guid reportId, CancellationToken ct = default)
    {
        var report = await _reportDb.Reports.AsNoTracking()
            .FirstOrDefaultAsync(r => r.ReportId == reportId, ct);

        return report is null
            ? null
            : new ReportStatusResponse(report.ReportId, report.Status, report.CreatedAt, report.UpdatedAt,
                DownloadUrlFor(report));
    }

    public async Task<ReportListResponse> GetReportsAsync(int page, int pageSize, string? email = null,
        ReportStatus? status = null, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _reportDb.Reports.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(email)) query = query.Where(r => r.Email == email);
        if (status is not null) query = query.Where(r => r.Status == status);

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(r => r.CreatedAt).ThenBy(r => r.ReportId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new ReportListItemDto(
                r.ReportId, r.Email, r.DateFrom, r.DateTo, r.Format, r.Status, r.CreatedAt, r.UpdatedAt))
            .ToListAsync(ct);

        return new ReportListResponse(items, page, pageSize, totalCount);
    }

    public async Task<ReportDownload> GetReportDownloadAsync(Guid reportId, CancellationToken ct = default)
    {
        var report = await _reportDb.Reports.AsNoTracking()
            .FirstOrDefaultAsync(r => r.ReportId == reportId, ct);
        if (report is null) return new ReportDownload(DownloadReportOutcome.NotFound);
        if (report.Status is not (ReportStatus.READY or ReportStatus.COMPLETED) || report.BlobUrl is null)
            return new ReportDownload(DownloadReportOutcome.NotReady);
        if (report.BlobUrlExpiresAt is { } expiresAt && expiresAt <= _timeProvider.GetUtcNow())
            return new ReportDownload(DownloadReportOutcome.Expired);

        var file = await _fileReader.TryGetAsync(reportId, ct);
        return file is null
            ? new ReportDownload(DownloadReportOutcome.NotReady)
            : new ReportDownload(DownloadReportOutcome.Ok, file);
    }

    private string? DownloadUrlFor(Report report)
    {
        var available = report.Status is ReportStatus.READY or ReportStatus.COMPLETED
                        && report.BlobUrl is not null
                        && (report.BlobUrlExpiresAt is null || report.BlobUrlExpiresAt > _timeProvider.GetUtcNow());
        return available ? $"/api/reports/{report.ReportId}/download" : null;
    }

    public async Task<ReportAuditResponse?> GetReportAuditAsync(Guid reportId, CancellationToken ct = default)
    {
        var exists = await _reportDb.Reports.AsNoTracking().AnyAsync(r => r.ReportId == reportId, ct);
        if (!exists) return null;

        var entries = await _auditDb.AuditEntries.AsNoTracking()
            .Where(e => e.ReportId == reportId)
            .OrderBy(e => e.OccurredAt)
            .Select(e => new ReportAuditEntryDto(e.EventType, e.OccurredAt, e.Details))
            .ToListAsync(ct);

        return new ReportAuditResponse(reportId, entries);
    }

    public async Task<DeleteReportOutcome> DeleteReportAsync(Guid reportId, CancellationToken ct = default)
    {
        var report = await _reportDb.Reports.FirstOrDefaultAsync(r => r.ReportId == reportId, ct);
        if (report is null) return DeleteReportOutcome.NotFound;
        if (report.Status != ReportStatus.PENDING) return DeleteReportOutcome.Conflict;

        await _producer.PublishReportEventAsync(reportId,
            EventMetadata.Root(reportId, EventTypes.ReportCancellationRequested, _timeProvider.GetUtcNow()),
            new ReportCancellationRequested(reportId), ct);

        return DeleteReportOutcome.Accepted;
    }

    public async Task<SendReportOutcome> SendReportAsync(Guid reportId, SendReportRequest request,
        CancellationToken ct = default)
    {
        var report = await _reportDb.Reports.AsNoTracking().FirstOrDefaultAsync(r => r.ReportId == reportId, ct);
        if (report is null) return SendReportOutcome.NotFound;
        if (report.Status is ReportStatus.PENDING or ReportStatus.CANCELLED or ReportStatus.FAILED)
            return SendReportOutcome.Conflict;

        await _producer.PublishReportEventAsync(reportId,
            EventMetadata.Root(reportId, EventTypes.ReportResendRequested, _timeProvider.GetUtcNow()),
            new ReportResendRequested(reportId, request.Email), ct);

        return SendReportOutcome.Accepted;
    }
}