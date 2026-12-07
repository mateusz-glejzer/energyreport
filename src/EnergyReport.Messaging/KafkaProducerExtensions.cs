using EnergyReport.Contracts;

namespace EnergyReport.Messaging;

public static class KafkaProducerExtensions
{
    public static Task PublishReportEventAsync<TPayload>(this IKafkaProducer producer, Guid reportId,
        EventMetadata metadata, TPayload payload, CancellationToken ct = default) =>
        producer.PublishAsync(Topics.EnergyReport, reportId.ToString(),
            new EventEnvelope<TPayload>(metadata, payload), ct);
}
