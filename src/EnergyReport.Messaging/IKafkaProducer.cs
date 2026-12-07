using EnergyReport.Contracts;

namespace EnergyReport.Messaging;

public interface IKafkaProducer
{
    Task PublishAsync<TPayload>(string topic, string key, EventEnvelope<TPayload> envelope,
                                 CancellationToken ct = default);
}
