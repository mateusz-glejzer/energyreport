namespace EnergyReport.Orchestrator.Data;

public class ReportAuditEntry
{
    public Guid Id { get; set; }
    public Guid ReportId { get; set; }
    public string EventType { get; set; } = default!;

    public Guid CorrelationId { get; set; }

    public string? Details { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
}
