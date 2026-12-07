using EnergyReport.Contracts;

namespace EnergyReport.Orchestrator.Data;

public class 
    Report
{
    public Guid ReportId { get; set; }
    public string Email { get; set; } = default!;
    public DateOnly DateFrom { get; set; }
    public DateOnly DateTo { get; set; }
    public List<string> MeteringPoints { get; set; } = new();
    public ReportFormat Format { get; set; }
    public ReportStatus Status { get; set; }
    public string? BlobUrl { get; set; }
    public DateTimeOffset? BlobUrlExpiresAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
