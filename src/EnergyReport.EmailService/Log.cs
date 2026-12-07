namespace EnergyReport.EmailService;

internal static partial class Log
{
    [LoggerMessage(EventId = 4000, Level = LogLevel.Information,
        Message = "Report {ReportId} emailed to {Email} ({EventType})")]
    public static partial void ReportEmailed(this ILogger logger, Guid reportId, string email, string eventType);

    [LoggerMessage(EventId = 4001, Level = LogLevel.Warning,
        Message = "Resend of report {ReportId} dropped: unknown report or no file link")]
    public static partial void ResendWithoutLink(this ILogger logger, Guid reportId);

    [LoggerMessage(EventId = 4002, Level = LogLevel.Warning,
        Message = "Resend of report {ReportId} dropped: link expired at {ExpiresAt}")]
    public static partial void ResendLinkExpired(this ILogger logger, Guid reportId, DateTimeOffset expiresAt);
}
