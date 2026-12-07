using Confluent.Kafka;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EnergyReport.Messaging;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddEnergyReportMessaging(
        this IServiceCollection services,
        Action<OutboxProcessorOptions>? configureOptions = null)
    {
        services.AddSingleton(TimeProvider.System);

        if (configureOptions is not null)
            services.Configure(configureOptions);
        else
            services.AddOptions<OutboxProcessorOptions>();

        services.AddScoped<IOutboxRepository, EfOutboxRepository>();
        services.AddScoped<IEventDeduplicationStore, EfEventDeduplicationStore>();
        services.AddScoped<IKafkaProducer, OutboxKafkaProducer>();

        services.AddHostedService<OutboxProcessor>();

        return services;
    }

    public static IServiceCollection AddEnergyReportConsumer<TDispatcher>(this IServiceCollection services,
        Action<KafkaConsumerOptions>? configureOptions = null)
        where TDispatcher : class, IEventDispatcher
    {
        var options = services.AddOptions<KafkaConsumerOptions>();
        if (configureOptions is not null)
            options.Configure(configureOptions);

        services.AddScoped<TDispatcher>();
        services.AddHostedService<KafkaConsumerService<TDispatcher>>();
        return services;
    }
}

public static class KafkaSettings
{
    public static string BootstrapServers(IConfiguration configuration) =>
        configuration["Kafka:BootstrapServers"] ?? "localhost:9092";

    public static ProducerConfig Producer(IConfiguration configuration) =>
        new() { BootstrapServers = BootstrapServers(configuration) };

    public static ConsumerConfig Consumer(IConfiguration configuration, string defaultGroupId) => new()
    {
        BootstrapServers = BootstrapServers(configuration),
        GroupId = configuration["Kafka:ConsumerGroup"] ?? defaultGroupId,
        EnableAutoCommit = false,
        AutoOffsetReset = AutoOffsetReset.Earliest
    };
}
