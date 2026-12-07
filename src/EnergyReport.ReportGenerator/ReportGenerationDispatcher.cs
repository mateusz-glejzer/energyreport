using System.Text.Json;
using EnergyReport.Contracts;
using EnergyReport.Messaging;
using EnergyReport.ReportGenerator.Blob;
using EnergyReport.ReportGenerator.Data;
using EnergyReport.ReportGenerator.Generation;
using EnergyReport.ReportGenerator.Metering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EnergyReport.ReportGenerator;

public class ReportGenerationDispatcher : EventDispatcherBase
{
    private readonly ReportGeneratorDbContext _reportDb;
    private readonly OutboxDbContext _outboxDb;
    private readonly IEventDeduplicationStore _deduplicationStore;
    private readonly IKafkaProducer _producer;
    private readonly IReportBlobStore _blobStore;
    private readonly IMeteringDataProvider _meteringData;
    private readonly IReportFileBuilderResolver _builders;
    private readonly TimeProvider _time;
    private readonly ReportBlobOptions _blobOptions;
    private readonly ReportGenerationOptions _generationOptions;

    public ReportGenerationDispatcher(
        ReportGeneratorDbContext reportDb,
        OutboxDbContext outboxDb,
        IEventDeduplicationStore deduplicationStore,
        IKafkaProducer producer,
        IReportBlobStore blobStore,
        IMeteringDataProvider meteringData,
        IReportFileBuilderResolver builders,
        TimeProvider time,
        IOptions<ReportBlobOptions> blobOptions,
        IOptions<ReportGenerationOptions> generationOptions,
        ILogger<ReportGenerationDispatcher> logger)
        : base(deduplicationStore, logger)
    {
        _reportDb = reportDb;
        _outboxDb = outboxDb;
        _deduplicationStore = deduplicationStore;
        _producer = producer;
        _blobStore = blobStore;
        _meteringData = meteringData;
        _builders = builders;
        _time = time;
        _blobOptions = blobOptions.Value;
        _generationOptions = generationOptions.Value;
    }

    private static readonly ReportStatus[] GeneratableStatuses = [ReportStatus.ACCEPTED, ReportStatus.GENERATED];

    protected override bool Handles(string eventType) => eventType == EventTypes.ReportAccepted;

    protected override async Task HandleAsync(EventMetadata metadata, JsonElement payload, CancellationToken ct)
    {
        var accepted = EventPayload.Deserialize<ReportAccepted>(payload);

        var status = await CurrentStatusAsync(accepted.ReportId, ct);
        if (status is { } current && !GeneratableStatuses.Contains(current))
        {
            await _deduplicationStore.MarkProcessedAsync(metadata.EventId, ct);
            Logger.GenerationSkipped(accepted.ReportId, current);
            return;
        }

        var outcome = await GenerateWithRetryAsync(accepted, ct);

        var published = true;
        await using (var transaction = await SharedTransaction.BeginAsync([_outboxDb, _reportDb], ct))
        {
            if (outcome.BlobUrl is not null)
            {
                published = await TryMarkGeneratedAsync(accepted.ReportId, outcome.BlobUrl, outcome.UrlExpiresAt, ct);
                if (published)
                {
                    await _producer.PublishReportEventAsync(accepted.ReportId,
                        EventMetadata.CausedBy(metadata, EventTypes.ReportGenerated, _time.GetUtcNow()),
                        new ReportGenerated(accepted.ReportId, accepted.Email, accepted.DateFrom, accepted.DateTo,
                            accepted.MeteringPoints, accepted.Format, outcome.BlobUrl, outcome.UrlExpiresAt), ct);
                }
            }
            else
            {
                await _producer.PublishReportEventAsync(accepted.ReportId,
                    EventMetadata.CausedBy(metadata, EventTypes.ReportGenerationFailed, _time.GetUtcNow()),
                    new ReportGenerationFailed(accepted.ReportId, outcome.FailureReason ?? "unknown error",
                        outcome.Attempts), ct);
            }

            await _deduplicationStore.MarkProcessedAsync(metadata.EventId, ct);
            await transaction.CommitAsync(ct);
        }

        if (!published)
            return;
        if (outcome.BlobUrl is null)
            Logger.GenerationFailed(accepted.ReportId, outcome.Attempts);
        else if (outcome.ReusedExistingFile)
            Logger.ReportRepublished(accepted.ReportId);
        else
            Logger.ReportGenerated(accepted.ReportId, accepted.Format);
    }

    private async Task<GenerationOutcome> GenerateWithRetryAsync(ReportAccepted accepted, CancellationToken ct)
    {
        var maxAttempts = Math.Max(1, _generationOptions.MaxAttempts);

        for (var attempt = 1; ; attempt++)
        {
            var urlExpiresAt = _time.GetUtcNow().Add(_blobOptions.UrlTtl);
            try
            {
                var existingUrl = await _blobStore.TryGetUrlAsync(accepted.ReportId, urlExpiresAt, ct);
                if (existingUrl is not null)
                    return new GenerationOutcome(existingUrl, urlExpiresAt, ReusedExistingFile: true, attempt, null);

                var blobUrl = await GenerateAndStoreAsync(accepted, urlExpiresAt, ct);
                return new GenerationOutcome(blobUrl, urlExpiresAt, ReusedExistingFile: false, attempt, null);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                if (attempt >= maxAttempts)
                    return new GenerationOutcome(null, urlExpiresAt, ReusedExistingFile: false, attempt, ex.Message);

                Logger.GenerationRetry(ex, accepted.ReportId, attempt, maxAttempts);

                if (_generationOptions.RetryDelay > TimeSpan.Zero)
                    await Task.Delay(_generationOptions.RetryDelay, _time, ct);
            }
        }
    }

    private async Task<string> GenerateAndStoreAsync(ReportAccepted accepted, DateTimeOffset urlExpiresAt, CancellationToken ct)
    {
        var aggregates = await _meteringData.AggregateAsync(
            accepted.MeteringPoints, accepted.DateFrom, accepted.DateTo, ct);

        var builder = _builders.Resolve(accepted.Format);
        var content = new ReportContent(accepted.ReportId, accepted.DateFrom, accepted.DateTo, accepted.Format, aggregates);
        var bytes = builder.Build(content);
        var fileName = $"report-{accepted.ReportId}{builder.FileExtension}";

        return await _blobStore.StoreAsync(accepted.ReportId, fileName, bytes, builder.ContentType, urlExpiresAt, ct);
    }

    private async Task<bool> TryMarkGeneratedAsync(Guid reportId, string blobUrl, DateTimeOffset urlExpiresAt,
        CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        var updated = await _reportDb.Reports
            .Where(r => r.ReportId == reportId && GeneratableStatuses.Contains(r.Status))
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.Status, ReportStatus.GENERATED)
                .SetProperty(r => r.BlobUrl, blobUrl)
                .SetProperty(r => r.BlobUrlExpiresAt, urlExpiresAt)
                .SetProperty(r => r.UpdatedAt, now), ct);
        if (updated == 1)
            return true;

        var current = await CurrentStatusAsync(reportId, ct);
        if (current is null)
        {
            Logger.ReportRowMissing(reportId);
            return true;
        }

        Logger.ReportChangedDuringGeneration(reportId, current.Value);
        return false;
    }

    private Task<ReportStatus?> CurrentStatusAsync(Guid reportId, CancellationToken ct) =>
        _reportDb.Reports.AsNoTracking()
            .Where(r => r.ReportId == reportId)
            .Select(r => (ReportStatus?)r.Status)
            .FirstOrDefaultAsync(ct);

    private sealed record GenerationOutcome(string? BlobUrl, DateTimeOffset UrlExpiresAt, bool ReusedExistingFile, int Attempts,
        string? FailureReason);
}
