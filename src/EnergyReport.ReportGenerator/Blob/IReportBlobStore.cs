namespace EnergyReport.ReportGenerator.Blob;

public interface IReportBlobStore
{
    Task<string> StoreAsync(Guid reportId, string fileName, byte[] content, string contentType,
        DateTimeOffset urlExpiresAt, CancellationToken ct = default);
    Task<string?> TryGetUrlAsync(Guid reportId, DateTimeOffset urlExpiresAt, CancellationToken ct = default);
}
