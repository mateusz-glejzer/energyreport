using Confluent.Kafka;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EnergyReport.Messaging;

public sealed class KafkaConsumerService<TDispatcher> : BackgroundService
    where TDispatcher : IEventDispatcher
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ConsumerConfig _consumerConfig;
    private readonly IKafkaTransport _transport;
    private readonly KafkaConsumerOptions _options;
    private readonly TimeProvider _time;
    private readonly ILogger<KafkaConsumerService<TDispatcher>> _logger;

    private TopicPartitionOffset? _failingOffset;
    private int _failedAttempts;

    public KafkaConsumerService(
        IServiceScopeFactory scopeFactory,
        ConsumerConfig consumerConfig,
        IKafkaTransport transport,
        IOptions<KafkaConsumerOptions> options,
        TimeProvider time,
        ILogger<KafkaConsumerService<TDispatcher>> logger)
    {
        _scopeFactory = scopeFactory;
        _consumerConfig = consumerConfig;
        _transport = transport;
        _options = options.Value;
        _time = time;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();

        using var consumer = new ConsumerBuilder<string, string>(_consumerConfig).Build();
        consumer.Subscribe(_options.Topic);
        _logger.ConsumerStarted(typeof(TDispatcher).Name, _options.Topic, _consumerConfig.GroupId);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                ConsumeResult<string, string> result;
                try
                {
                    result = consumer.Consume(stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (ConsumeException ex)
                {
                    _logger.ConsumeFailed(ex);
                    continue;
                }

                if (result?.Message?.Value is null)
                    continue;

                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var dispatcher = scope.ServiceProvider.GetRequiredService<TDispatcher>();
                    await dispatcher.DispatchAsync(result.Message.Value, stoppingToken);

                    Commit(consumer, result);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    if (!await HandleFailureAsync(consumer, result, ex, stoppingToken))
                        break;
                }
            }
        }
        finally
        {
            consumer.Close();
        }
    }

    private void Commit(IConsumer<string, string> consumer, ConsumeResult<string, string> result)
    {
        consumer.Commit(result);
        _failingOffset = null;
        _failedAttempts = 0;
    }

    private async Task<bool> HandleFailureAsync(IConsumer<string, string> consumer,
        ConsumeResult<string, string> result, Exception ex, CancellationToken stoppingToken)
    {
        var attempt = RegisterFailure(result.TopicPartitionOffset);

        if (attempt >= _options.MaxAttempts && await TryDeadLetterAsync(result, ex, stoppingToken))
        {
            Commit(consumer, result);
            return true;
        }

        var delay = _options.RetryDelayFor(attempt);
        _logger.MessageRetry(ex, result.TopicPartitionOffset, attempt, _options.MaxAttempts, delay);

        try
        {
            consumer.Seek(result.TopicPartitionOffset);
        }
        catch (KafkaException seekEx)
        {
            _logger.SeekSkipped(seekEx, result.TopicPartitionOffset);
        }

        try
        {
            await Task.Delay(delay, _time, stoppingToken);
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    private int RegisterFailure(TopicPartitionOffset offset)
    {
        var sameMessage = _failingOffset is not null
                          && _failingOffset.Topic == offset.Topic
                          && _failingOffset.Partition == offset.Partition
                          && _failingOffset.Offset == offset.Offset;

        _failingOffset = offset;
        _failedAttempts = sameMessage ? _failedAttempts + 1 : 1;
        return _failedAttempts;
    }

    private async Task<bool> TryDeadLetterAsync(ConsumeResult<string, string> result, Exception ex, CancellationToken ct)
    {
        var deadLetterTopic = _options.DeadLetterTopicFor(_consumerConfig.GroupId);
        try
        {
            await _transport.PublishRawAsync(deadLetterTopic, result.Message.Key ?? string.Empty, result.Message.Value, ct);
            _logger.MessageDeadLettered(ex, result.TopicPartitionOffset, _failedAttempts, deadLetterTopic);
            return true;
        }
        catch (Exception dlqEx) when (dlqEx is not OperationCanceledException)
        {
            _logger.MessageDeadLetterFailed(dlqEx, result.TopicPartitionOffset, deadLetterTopic);
            return false;
        }
    }
}
