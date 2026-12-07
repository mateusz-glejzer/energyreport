using System.Globalization;
using System.Text;
using EnergyReport.Contracts;

namespace EnergyReport.ReportGenerator.Generation;

public class CsvReportBuilder : IReportFileBuilder
{
    public ReportFormat Format => ReportFormat.CSV;
    public string FileExtension => ".csv";
    public string ContentType => "text/csv";

    public byte[] Build(ReportContent content)
    {
        var sb = new StringBuilder();
        sb.Append("# ReportId,").Append(content.ReportId).Append('\n');
        sb.Append("# Period,").Append(content.DateFrom.ToString("O")).Append("..").Append(content.DateTo.ToString("O")).Append('\n');
        sb.Append("MeteringPoint,TotalConsumptionKwh,PeakDemandKw,ReadingCount\n");

        foreach (var r in content.Rows)
        {
            sb.Append(Escape(r.MeteringPoint)).Append(',')
              .Append(r.TotalConsumptionKwh.ToString(CultureInfo.InvariantCulture)).Append(',')
              .Append(r.PeakDemandKw.ToString(CultureInfo.InvariantCulture)).Append(',')
              .Append(r.ReadingCount.ToString(CultureInfo.InvariantCulture)).Append('\n');
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static string Escape(string value)
    {
        if (value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) < 0)
            return value;
        return '"' + value.Replace("\"", "\"\"") + '"';
    }
}
