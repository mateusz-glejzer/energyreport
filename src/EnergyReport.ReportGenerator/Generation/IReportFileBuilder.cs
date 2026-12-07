using EnergyReport.Contracts;
using EnergyReport.ReportGenerator.Metering;

namespace EnergyReport.ReportGenerator.Generation;

public record ReportContent(
    Guid ReportId,
    DateOnly DateFrom,
    DateOnly DateTo,
    ReportFormat Format,
    IReadOnlyList<MeteringPointAggregate> Rows);

public interface IReportFileBuilder
{
    ReportFormat Format { get; }

    string FileExtension { get; }

    string ContentType { get; }

    byte[] Build(ReportContent content);
}
