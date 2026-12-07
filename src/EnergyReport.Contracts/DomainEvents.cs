namespace EnergyReport.Contracts;

public record ReportRequested(
    Guid ReportId,
    string Email,
    DateOnly DateFrom,
    DateOnly DateTo,
    IReadOnlyList<string> MeteringPoints,
    ReportFormat Format);

public record ReportAccepted(
    Guid ReportId,
    string Email,
    DateOnly DateFrom,
    DateOnly DateTo,
    IReadOnlyList<string> MeteringPoints,
    ReportFormat Format);

public record ReportGenerated(
    Guid ReportId,
    string Email,
    DateOnly DateFrom,
    DateOnly DateTo,
    IReadOnlyList<string> MeteringPoints,
    ReportFormat Format,
    string BlobUrl,
    DateTimeOffset? BlobUrlExpiresAt = null);

public record ReportReady(
    Guid ReportId,
    string Email,
    DateOnly DateFrom,
    DateOnly DateTo,
    IReadOnlyList<string> MeteringPoints,
    ReportFormat Format,
    string BlobUrl,
    DateTimeOffset? BlobUrlExpiresAt = null);

public record ReportSent(
    Guid ReportId,
    string Email,
    DateTimeOffset SentAt);

public record ReportCancellationRequested(
    Guid ReportId);

public record ReportGenerationFailed(
    Guid ReportId,
    string Reason,
    int Attempt);

public record ReportResendRequested(
    Guid ReportId,
    string Email);
