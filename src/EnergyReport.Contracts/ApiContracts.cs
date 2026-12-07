namespace EnergyReport.Contracts;

public record CreateReportRequest(
    string Email,
    DateOnly DateFrom,
    DateOnly DateTo,
    IReadOnlyList<string> MeteringPoints,
    ReportFormat Format);

public record CreateReportResponse(Guid ReportId, string StatusUrl);

public record ReportStatusResponse(
    Guid ReportId,
    ReportStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string? DownloadUrl = null);

public record ReportListItemDto(
    Guid ReportId,
    string Email,
    DateOnly DateFrom,
    DateOnly DateTo,
    ReportFormat Format,
    ReportStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public record ReportListResponse(
    IReadOnlyList<ReportListItemDto> Items,
    int Page,
    int PageSize,
    int TotalCount);

public record ReportAuditEntryDto(
    string EventType,
    DateTimeOffset OccurredAt,
    string? Details);

public record ReportAuditResponse(
    Guid ReportId,
    IReadOnlyList<ReportAuditEntryDto> Entries);

public record SendReportRequest(string Email);

public record ReportActionAcceptedResponse(Guid ReportId, string Status);

public record ApiErrorResponse(string Error);
