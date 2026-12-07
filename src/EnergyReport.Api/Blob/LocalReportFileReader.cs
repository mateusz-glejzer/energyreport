using Microsoft.Extensions.Options;

namespace EnergyReport.Api.Blob;

public class LocalReportFileReader : IReportFileReader
{
    private readonly ReportBlobOptions _options;

    public LocalReportFileReader(IOptions<ReportBlobOptions> options)
    {
        _options = options.Value;
    }

    public Task<ReportFile?> TryGetAsync(Guid reportId, CancellationToken ct = default)
    {
        var dir = Path.Combine(_options.RootPath, reportId.ToString());
        var path = Directory.Exists(dir) ? Directory.EnumerateFiles(dir).FirstOrDefault() : null;
        if (path is null) return Task.FromResult<ReportFile?>(null);

        var stream = File.OpenRead(path);
        var fileName = Path.GetFileName(path);
        return Task.FromResult<ReportFile?>(new ReportFile(stream, ContentTypeFor(fileName), fileName));
    }

    private static string ContentTypeFor(string fileName) => Path.GetExtension(fileName).ToLowerInvariant() switch
    {
        ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        ".csv" => "text/csv",
        _ => "application/octet-stream"
    };
}
