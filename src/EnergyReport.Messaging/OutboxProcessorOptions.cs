namespace EnergyReport.Messaging;

public class OutboxProcessorOptions
{
    public TimeSpan PollInterval { get; set; } = TimeSpan.FromSeconds(5);

    public int BatchSize { get; set; } = 100;

    public int MaxAttempts { get; set; } = 5;

    public TimeSpan[] BackoffDelays { get; set; } =
    [
        TimeSpan.FromSeconds(5),
        TimeSpan.FromSeconds(10),
        TimeSpan.FromSeconds(20),
        TimeSpan.FromSeconds(40)
    ];

    public string DeadLetterSuffix { get; set; } = ".deadletter";

    public TimeSpan BackoffFor(int attemptsMade)
    {
        if (BackoffDelays.Length == 0) return TimeSpan.Zero;
        var index = Math.Min(attemptsMade - 1, BackoffDelays.Length - 1);
        return BackoffDelays[Math.Max(index, 0)];
    }
}
