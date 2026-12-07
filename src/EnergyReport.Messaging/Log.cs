using Confluent.Kafka;
using Microsoft.Extensions.Logging;

namespace EnergyReport.Messaging;

internal static partial class Log
{
    [LoggerMessage(EventId = 1000, Level = LogLevel.Error, Message = "Outbox processing cycle failed")]
    public static partial void OutboxCycleFailed(this ILogger logger, Exception exception);

    [LoggerMessage(EventId = 1001, Level = LogLevel.Warning,
        Message = "Outbox message {OutboxId} failed on attempt {Attempt}, next try in {Delay}")]
    public static partial void OutboxPublishRetry(this ILogger logger, Exception exception, Guid outboxId, int attempt,
        TimeSpan delay);

    [LoggerMessage(EventId = 1002, Level = LogLevel.Error,
        Message = "Outbox message {OutboxId} failed {MaxAttempts} times, moving it to the dead-letter topic")]
    public static partial void OutboxPublishExhausted(this ILogger logger, Exception exception, Guid outboxId,
        int maxAttempts);

    [LoggerMessage(EventId = 1003, Level = LogLevel.Error,
        Message = "Outbox message {OutboxId} could not be written to the dead-letter topic")]
    public static partial void OutboxDeadLetterFailed(this ILogger logger, Exception exception, Guid outboxId);

    [LoggerMessage(EventId = 1100, Level = LogLevel.Information,
        Message = "{Dispatcher} listening on {Topic}, consumer group {GroupId}")]
    public static partial void ConsumerStarted(this ILogger logger, string dispatcher, string topic, string groupId);

    [LoggerMessage(EventId = 1101, Level = LogLevel.Error, Message = "Kafka consume error")]
    public static partial void ConsumeFailed(this ILogger logger, Exception exception);

    [LoggerMessage(EventId = 1102, Level = LogLevel.Warning,
        Message = "Message at {Position} failed on attempt {Attempt} of {MaxAttempts}, next try in {Delay}")]
    public static partial void MessageRetry(this ILogger logger, Exception exception, TopicPartitionOffset position,
        int attempt, int maxAttempts, TimeSpan delay);

    [LoggerMessage(EventId = 1103, Level = LogLevel.Information,
        Message = "Could not seek back to {Position}, partition no longer assigned")]
    public static partial void SeekSkipped(this ILogger logger, Exception exception, TopicPartitionOffset position);

    [LoggerMessage(EventId = 1104, Level = LogLevel.Error,
        Message = "Message at {Position} failed {Attempts} times, moved to {DeadLetterTopic}")]
    public static partial void MessageDeadLettered(this ILogger logger, Exception exception, TopicPartitionOffset position,
        int attempts, string deadLetterTopic);

    [LoggerMessage(EventId = 1105, Level = LogLevel.Error,
        Message = "Message at {Position} could not be written to {DeadLetterTopic}, it stays on the main topic")]
    public static partial void MessageDeadLetterFailed(this ILogger logger, Exception exception,
        TopicPartitionOffset position, string deadLetterTopic);

    [LoggerMessage(EventId = 1200, Level = LogLevel.Error, Message = "Malformed event envelope, discarded")]
    public static partial void EnvelopeMalformed(this ILogger logger, Exception exception);

    [LoggerMessage(EventId = 1201, Level = LogLevel.Warning, Message = "Event envelope without metadata, discarded")]
    public static partial void EnvelopeWithoutMetadata(this ILogger logger);

    [LoggerMessage(EventId = 1202, Level = LogLevel.Debug, Message = "{EventType} {EventId} is not handled here")]
    public static partial void EventNotHandled(this ILogger logger, string eventType, Guid eventId);

    [LoggerMessage(EventId = 1203, Level = LogLevel.Information, Message = "Duplicate {EventType} {EventId} skipped")]
    public static partial void DuplicateEventSkipped(this ILogger logger, string eventType, Guid eventId);
}
