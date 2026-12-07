using EnergyReport.Contracts;

namespace EnergyReport.ReportGenerator.Generation;

public interface IReportFileBuilderResolver
{
    IReportFileBuilder Resolve(ReportFormat format);
}

public class ReportFileBuilderResolver : IReportFileBuilderResolver
{
    private readonly IReadOnlyDictionary<ReportFormat, IReportFileBuilder> _builders;

    public ReportFileBuilderResolver(IEnumerable<IReportFileBuilder> builders)
    {
        _builders = builders.ToDictionary(b => b.Format);
    }

    public IReportFileBuilder Resolve(ReportFormat format) =>
        _builders.TryGetValue(format, out var builder)
            ? builder
            : throw new NotSupportedException($"No report file builder registered for format {format}");
}
