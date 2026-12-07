namespace EnergyReport.Api.Data;

public class ReportAuditEntry
{
    public Guid Id { get; set; }
    public Guid ReportId { get; set; }
    public string EventType { get; set; } = default!;
    public string? Details { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
}
