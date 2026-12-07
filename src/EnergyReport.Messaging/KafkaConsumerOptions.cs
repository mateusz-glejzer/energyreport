using EnergyReport.Contracts;

namespace EnergyReport.Messaging;

public class KafkaConsumerOptions
{
    public string Topic { get; set; } = Topics.EnergyReport;

    public int MaxAttempts { get; set; } = 5;

    public TimeSpan[] RetryDelays { get; set; } =
    [
        TimeSpan.FromSeconds(1),
        TimeSpan.FromSeconds(2),
        TimeSpan.FromSeconds(5),
        TimeSpan.FromSeconds(10)
    ];

    public TimeSpan RetryDelayFor(int failedAttempts)
    {
        if (RetryDelays.Length == 0) return TimeSpan.Zero;
        return RetryDelays[Math.Clamp(failedAttempts - 1, 0, RetryDelays.Length - 1)];
    }

    public string DeadLetterTopicFor(string groupId) => $"{Topic}.{groupId}.deadletter";
}
