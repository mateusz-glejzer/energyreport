using System.Text.Json;
using EnergyReport.Contracts;
using EnergyReport.EmailService.Data;
using EnergyReport.EmailService.Email;
using EnergyReport.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EnergyReport.EmailService;

public class EmailDispatcher : EventDispatcherBase
{
    private readonly OutboxDbContext _outboxDb;
    private readonly ReportDbContext _reportDb;
    private readonly IEventDeduplicationStore _deduplicationStore;
    private readonly IEmailSender _emailSender;
    private readonly IKafkaProducer _producer;
    private readonly TimeProvider _time;

    public EmailDispatcher(
        OutboxDbContext outboxDb,
        ReportDbContext reportDb,
        IEventDeduplicationStore deduplicationStore,
        IEmailSender emailSender,
        IKafkaProducer producer,
        TimeProvider time,
        ILogger<EmailDispatcher> logger)
        : base(deduplicationStore, logger)
    {
        _outboxDb = outboxDb;
        _reportDb = reportDb;
        _deduplicationStore = deduplicationStore;
        _emailSender = emailSender;
        _producer = producer;
        _time = time;
    }

    protected override bool Handles(string eventType) =>
        eventType is EventTypes.ReportReady or EventTypes.ReportResendRequested;

    protected override async Task HandleAsync(EventMetadata metadata, JsonElement payload, CancellationToken ct)
    {
        if (metadata.EventType == EventTypes.ReportReady)
        {
            var ready = EventPayload.Deserialize<ReportReady>(payload);
            await NotifyAsync(metadata, ready.ReportId, ready.Email,
                ready.Format, ready.DateFrom, ready.DateTo, ready.BlobUrl, ready.BlobUrlExpiresAt, ct);
            return;
        }

        var resend = EventPayload.Deserialize<ReportResendRequested>(payload);

        var report = await _reportDb.Reports.AsNoTracking()
            .FirstOrDefaultAsync(r => r.ReportId == resend.ReportId, ct);
        if (report?.BlobUrl is null)
        {
            Logger.ResendWithoutLink(resend.ReportId);
            return;
        }
        if (report.BlobUrlExpiresAt is { } expiresAt && expiresAt <= _time.GetUtcNow())
        {
            Logger.ResendLinkExpired(resend.ReportId, expiresAt);
            return;
        }

        await NotifyAsync(metadata, resend.ReportId, resend.Email,
            report.Format, report.DateFrom, report.DateTo, report.BlobUrl, report.BlobUrlExpiresAt, ct);
    }

    private async Task NotifyAsync(EventMetadata source, Guid reportId, string email,
        ReportFormat format, DateOnly dateFrom, DateOnly dateTo, string blobUrl, DateTimeOffset? expiresAt,
        CancellationToken ct)
    {
        await SendEmailAsync(email, format, dateFrom, dateTo, blobUrl, expiresAt, ct);

        await using (var transaction = await SharedTransaction.BeginAsync([_outboxDb], ct))
        {
            var sentAt = _time.GetUtcNow();
            await _producer.PublishReportEventAsync(reportId,
                EventMetadata.CausedBy(source, EventTypes.ReportSent, sentAt),
                new ReportSent(reportId, email, sentAt), ct);
            await _deduplicationStore.MarkProcessedAsync(source.EventId, ct);
            await transaction.CommitAsync(ct);
        }

        Logger.ReportEmailed(reportId, email, source.EventType);
    }

    private Task SendEmailAsync(string email, ReportFormat format, DateOnly dateFrom, DateOnly dateTo,
        string blobUrl, DateTimeOffset? expiresAt, CancellationToken ct)
    {
        const string subject = "Your energy report is ready";
        var expiry = expiresAt is { } at
            ? $"This link expires on {at.UtcDateTime:yyyy-MM-dd HH:mm} UTC."
            : "This link expires after a limited time.";
        var body =
            $"""
             Your requested energy report ({format}) for the period {dateFrom:yyyy-MM-dd} to {dateTo:yyyy-MM-dd} is ready.

             Download link: {blobUrl}

             {expiry}
             """;

        return _emailSender.SendAsync(email, subject, body, ct);
    }
}
