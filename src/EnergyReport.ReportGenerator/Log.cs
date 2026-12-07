using EnergyReport.Contracts;

namespace EnergyReport.ReportGenerator;

internal static partial class Log
{
    [LoggerMessage(EventId = 3000, Level = LogLevel.Information, Message = "Report {ReportId} generated as {Format}")]
    public static partial void ReportGenerated(this ILogger logger, Guid reportId, ReportFormat format);

    [LoggerMessage(EventId = 3001, Level = LogLevel.Information,
        Message = "Report {ReportId} was already generated, ReportGenerated published again")]
    public static partial void ReportRepublished(this ILogger logger, Guid reportId);

    [LoggerMessage(EventId = 3002, Level = LogLevel.Warning,
        Message = "Generating report {ReportId} failed on attempt {Attempt} of {MaxAttempts}, retrying")]
    public static partial void GenerationRetry(this ILogger logger, Exception exception, Guid reportId, int attempt,
        int maxAttempts);

    [LoggerMessage(EventId = 3003, Level = LogLevel.Error,
        Message = "Report {ReportId} failed after {Attempts} attempt(s), ReportGenerationFailed published")]
    public static partial void GenerationFailed(this ILogger logger, Guid reportId, int attempts);

    [LoggerMessage(EventId = 3004, Level = LogLevel.Warning,
        Message = "Report {ReportId} has no row in Reports, status not updated")]
    public static partial void ReportRowMissing(this ILogger logger, Guid reportId);

    [LoggerMessage(EventId = 3005, Level = LogLevel.Information,
        Message = "Report {ReportId} is {Status}, generation skipped")]
    public static partial void GenerationSkipped(this ILogger logger, Guid reportId, ReportStatus status);

    [LoggerMessage(EventId = 3006, Level = LogLevel.Warning,
        Message = "Report {ReportId} became {Status} during generation, ReportGenerated not published")]
    public static partial void ReportChangedDuringGeneration(this ILogger logger, Guid reportId, ReportStatus status);
}
