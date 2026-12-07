using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace EnergyReport.ReportGenerator.Metering;

public class MockMeteringDataProvider : IMeteringDataProvider
{
    private const int ReadingsPerDay = 24;
    private const double MinDailyKwh = 8.0;
    private const int DailyKwhSteps = 40;
    private const double MinPeakKw = 1.5;
    private const int PeakKwSteps = 60;
    private const double PeakKwStep = 0.1;

    public Task<IReadOnlyList<MeteringPointAggregate>> AggregateAsync(
        IReadOnlyList<string> meteringPoints, DateOnly dateFrom, DateOnly dateTo, CancellationToken ct = default)
    {
        var days = Math.Max(1, dateTo.DayNumber - dateFrom.DayNumber + 1);

        var rows = meteringPoints
            .Select(mp =>
            {
                var seed = StableSeed(mp, dateFrom, dateTo);
                var dailyKwh = MinDailyKwh + seed % DailyKwhSteps;
                var peakKw = MinPeakKw + (seed >> 8) % PeakKwSteps * PeakKwStep;

                return new MeteringPointAggregate(
                    MeteringPoint: mp,
                    TotalConsumptionKwh: Math.Round(dailyKwh * days, 2),
                    PeakDemandKw: Math.Round(peakKw, 2),
                    ReadingCount: days * ReadingsPerDay);
            })
            .ToList();

        return Task.FromResult<IReadOnlyList<MeteringPointAggregate>>(rows);
    }

    private static uint StableSeed(string meteringPoint, DateOnly dateFrom, DateOnly dateTo)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{meteringPoint}|{dateFrom:O}|{dateTo:O}"));
        return BinaryPrimitives.ReadUInt32LittleEndian(hash);
    }
}
