using Microsoft.Extensions.Options;

namespace EnergyReport.ReportGenerator.Blob;

public class LocalReportBlobStore : IReportBlobStore
{
    private readonly ReportBlobOptions _options;

    public LocalReportBlobStore(IOptions<ReportBlobOptions> options)
    {
        _options = options.Value;
    }

    public async Task<string> StoreAsync(Guid reportId, string fileName, byte[] content,
        string contentType, DateTimeOffset urlExpiresAt, CancellationToken ct = default)
    {
        var dir = DirectoryFor(reportId);
        Directory.CreateDirectory(dir);
        await File.WriteAllBytesAsync(Path.Combine(dir, fileName), content, ct);
        return BuildPresignedUrl(reportId, fileName, urlExpiresAt);
    }

    public Task<string?> TryGetUrlAsync(Guid reportId, DateTimeOffset urlExpiresAt, CancellationToken ct = default)
    {
        var dir = DirectoryFor(reportId);
        var file = Directory.Exists(dir)
            ? Directory.EnumerateFiles(dir).Select(Path.GetFileName).FirstOrDefault()
            : null;
        return Task.FromResult(file is null ? null : BuildPresignedUrl(reportId, file, urlExpiresAt));
    }

    private string DirectoryFor(Guid reportId) => Path.Combine(_options.RootPath, reportId.ToString());

    private string BuildPresignedUrl(Guid reportId, string fileName, DateTimeOffset urlExpiresAt)
    {
        var expires = urlExpiresAt.ToUnixTimeSeconds();
        return $"{_options.BaseUrl.TrimEnd('/')}/{reportId}/{fileName}?expires={expires}";
    }
}
