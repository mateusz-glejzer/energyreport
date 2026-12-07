using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EnergyReport.Messaging;

public class OutboxProcessor : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IKafkaTransport _transport;
    private readonly OutboxProcessorOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<OutboxProcessor> _logger;

    public OutboxProcessor(
        IServiceScopeFactory scopeFactory,
        IKafkaTransport transport,
        IOptions<OutboxProcessorOptions> options,
        TimeProvider timeProvider,
        ILogger<OutboxProcessor> logger)
    {
        _scopeFactory = scopeFactory;
        _transport = transport;
        _options = options.Value;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var repository = scope.ServiceProvider.GetRequiredService<IOutboxRepository>();
                await ProcessPendingAsync(repository, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.OutboxCycleFailed(ex);
            }

            try
            {
                await Task.Delay(_options.PollInterval, _timeProvider, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    public async Task ProcessPendingAsync(IOutboxRepository repository, CancellationToken ct = default)
    {
        var pending = await repository.GetPendingAsync(_options.BatchSize, ct);

        foreach (var message in pending)
        {
            var attemptNumber = message.AttemptCount + 1;
            try
            {
                await _transport.PublishRawAsync(message.Topic, message.Key, message.Payload, ct);
                await repository.MarkSentAsync(message.OutboxId, ct);
            }
            catch (Exception ex)
            {
                await HandleFailureAsync(repository, message, attemptNumber, ex, ct);
            }
        }
    }

    private async Task HandleFailureAsync(IOutboxRepository repository, OutboxMessage message,
                                          int attemptNumber, Exception ex, CancellationToken ct)
    {
        if (attemptNumber >= _options.MaxAttempts)
        {
            _logger.OutboxPublishExhausted(ex, message.OutboxId, _options.MaxAttempts);

            await PublishToDeadLetterAsync(message, ct);
            await repository.MarkFailedAsync(message.OutboxId, ex.Message, ct);
        }
        else
        {
            var delay = _options.BackoffFor(attemptNumber);
            var nextAttemptAt = _timeProvider.GetUtcNow() + delay;

            _logger.OutboxPublishRetry(ex, message.OutboxId, attemptNumber, delay);

            await repository.RescheduleAsync(message.OutboxId, nextAttemptAt, ex.Message, ct);
        }
    }

    private async Task PublishToDeadLetterAsync(OutboxMessage message, CancellationToken ct)
    {
        try
        {
            await _transport.PublishRawAsync(message.Topic + _options.DeadLetterSuffix,
                message.Key, message.Payload, ct);
        }
        catch (Exception dlqEx)
        {
            _logger.OutboxDeadLetterFailed(dlqEx, message.OutboxId);
        }
    }
}
