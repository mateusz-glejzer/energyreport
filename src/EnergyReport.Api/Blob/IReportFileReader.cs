namespace EnergyReport.Api.Blob;

public record ReportFile(Stream Content, string ContentType, string FileName);

public interface IReportFileReader
{
    Task<ReportFile?> TryGetAsync(Guid reportId, CancellationToken ct = default);
}
