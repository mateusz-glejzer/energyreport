using EnergyReport.Contracts;

namespace EnergyReport.EmailService.Data;

public class Report
{
    public Guid ReportId { get; set; }
    public DateOnly DateFrom { get; set; }
    public DateOnly DateTo { get; set; }
    public ReportFormat Format { get; set; }
    public string? BlobUrl { get; set; }
    public DateTimeOffset? BlobUrlExpiresAt { get; set; }
}
