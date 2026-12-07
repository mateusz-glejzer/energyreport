using EnergyReport.Contracts;

namespace EnergyReport.Api.Services;

public interface IEnergyReportService
{
    Task<Guid> CreateReportAsync(CreateReportRequest request, CancellationToken ct = default);
    Task<ReportStatusResponse?> GetReportStatusAsync(Guid reportId, CancellationToken ct = default);

    Task<ReportListResponse> GetReportsAsync(int page, int pageSize, string? email = null,
        ReportStatus? status = null, CancellationToken ct = default);

    Task<ReportDownload> GetReportDownloadAsync(Guid reportId, CancellationToken ct = default);
    Task<ReportAuditResponse?> GetReportAuditAsync(Guid reportId, CancellationToken ct = default);
    Task<DeleteReportOutcome> DeleteReportAsync(Guid reportId, CancellationToken ct = default);

    Task<SendReportOutcome> SendReportAsync(Guid reportId, SendReportRequest request,
        CancellationToken ct = default);
}