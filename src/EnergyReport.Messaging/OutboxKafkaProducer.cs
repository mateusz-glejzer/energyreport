using System.Text.Json;
using EnergyReport.Contracts;

namespace EnergyReport.Messaging;

public class OutboxKafkaProducer : IKafkaProducer
{
    private readonly IOutboxRepository _outboxRepository;
    private readonly TimeProvider _timeProvider;

    public OutboxKafkaProducer(IOutboxRepository outboxRepository, TimeProvider timeProvider)
    {
        _outboxRepository = outboxRepository;
        _timeProvider = timeProvider;
    }

    public Task PublishAsync<TPayload>(
        string topic,
        string key,
        EventEnvelope<TPayload> envelope,
        CancellationToken ct = default)
    {
        var message = new OutboxMessage
        {
            OutboxId = Guid.NewGuid(),
            Topic = topic,
            Key = key,
            Payload = JsonSerializer.Serialize(envelope, MessagingJson.Options),
            Status = OutboxStatus.PENDING,
            AttemptCount = 0,
            CreatedAt = _timeProvider.GetUtcNow(),
            NextAttemptAt = null
        };

        return _outboxRepository.SaveAsync(message, ct);
    }
}