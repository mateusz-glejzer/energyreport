namespace EnergyReport.ReportGenerator.Blob;

public class ReportBlobOptions
{
    public string RootPath { get; set; } = "./blob-data";
    public string BaseUrl { get; set; } = "http://localhost:9000/reports";
    public TimeSpan UrlTtl { get; set; } = TimeSpan.FromHours(72);
}
