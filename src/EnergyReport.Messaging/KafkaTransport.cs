using Confluent.Kafka;

namespace EnergyReport.Messaging;

public sealed class KafkaTransport : IKafkaTransport, IDisposable
{
    private readonly IProducer<string, string> _producer;

    public KafkaTransport(ProducerConfig config)
    {
        _producer = new ProducerBuilder<string, string>(config).Build();
    }

    public async Task PublishRawAsync(string topic, string key, string payload, CancellationToken ct = default)
    {
        await _producer.ProduceAsync(
            topic,
            new Message<string, string> { Key = key, Value = payload },
            ct);
    }

    public void Dispose()
    {
        _producer.Flush(TimeSpan.FromSeconds(5));
        _producer.Dispose();
    }
}
