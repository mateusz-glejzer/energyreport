namespace EnergyReport.ReportGenerator.Generation;

public class ReportGenerationOptions
{
    public int MaxAttempts { get; set; } = 3;

    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(2);
}
