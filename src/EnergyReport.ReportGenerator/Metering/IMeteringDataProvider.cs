namespace EnergyReport.ReportGenerator.Metering;

public record MeteringPointAggregate(
    string MeteringPoint,
    double TotalConsumptionKwh,
    double PeakDemandKw,
    int ReadingCount);

public interface IMeteringDataProvider
{
    Task<IReadOnlyList<MeteringPointAggregate>> AggregateAsync(
        IReadOnlyList<string> meteringPoints, DateOnly dateFrom, DateOnly dateTo,
        CancellationToken ct = default);
}
