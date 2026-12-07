namespace EnergyReport.Messaging;

public interface IKafkaTransport
{
    Task PublishRawAsync(string topic, string key, string payload, CancellationToken ct = default);
}
