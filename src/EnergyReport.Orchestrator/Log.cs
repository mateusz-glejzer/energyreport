namespace EnergyReport.Orchestrator;

internal static partial class Log
{
    [LoggerMessage(EventId = 2000, Level = LogLevel.Information, Message = "Processed {EventType} {EventId}")]
    public static partial void EventProcessed(this ILogger logger, string eventType, Guid eventId);
}
