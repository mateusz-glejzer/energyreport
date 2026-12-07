namespace EnergyReport.Contracts;

public static class EventTypes
{
    public const string ReportRequested = nameof(Contracts.ReportRequested);
    public const string ReportAccepted = nameof(Contracts.ReportAccepted);
    public const string ReportGenerated = nameof(Contracts.ReportGenerated);
    public const string ReportReady = nameof(Contracts.ReportReady);
    public const string ReportSent = nameof(Contracts.ReportSent);
    public const string ReportCancellationRequested = nameof(Contracts.ReportCancellationRequested);
    public const string ReportGenerationFailed = nameof(Contracts.ReportGenerationFailed);
    public const string ReportResendRequested = nameof(Contracts.ReportResendRequested);
}
