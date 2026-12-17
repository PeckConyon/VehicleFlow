using Confluent.Kafka;
using Microsoft.Extensions.Options;
using VehicleFlow.Dispatch.Api.Options;
using VehicleFlow.Dispatch.Api.Services;

namespace VehicleFlow.Dispatch.Api.Workers;

public sealed class BookingEventsConsumerWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<KafkaOptions> options,
    ILogger<BookingEventsConsumerWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunConsumerAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex) when (ex is not KafkaException { Error.IsFatal: true })
            {
                // Rejoin from committed offsets. Continuing to Consume on this client
                // could skip the failed record when a later offset is committed.
                logger.LogError(ex, "Dispatch interrupted. Rejoining Kafka in five seconds");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task RunConsumerAsync(CancellationToken stoppingToken)
    {
        var kafka = options.Value;
        var config = new ConsumerConfig
        {
            BootstrapServers = kafka.BootstrapServers,
            ClientId = kafka.ClientId,
            GroupId = kafka.GroupId,
            SecurityProtocol = kafka.SecurityProtocol,
            AutoOffsetReset = kafka.AutoOffsetReset,
            EnableAutoCommit = kafka.EnableAutoCommit,
            EnableAutoOffsetStore = kafka.EnableAutoOffsetStore
        };

        // One consumer per worker. Kafka assigns partitions across the group.
        var consumerBuilder = new ConsumerBuilder<string, string>(config);

        consumerBuilder.SetPartitionsAssignedHandler((_, partitions) =>
        {
            var assignedPartitions = string.Join(", ", partitions);

            logger.LogInformation(
                "Group {GroupId} assigned {Partitions}",
                kafka.GroupId,
                assignedPartitions);
        });

        using var consumer = consumerBuilder.Build();

        try
        {
            consumer.Subscribe(kafka.Topic);
            while (!stoppingToken.IsCancellationRequested)
            {
                var result = consumer.Consume(stoppingToken);

                logger.LogInformation("Handling {TopicPartitionOffset}", result.TopicPartitionOffset);

                // A fresh context per event keeps tracked changes out of the next attempt.
                await using var scope = scopeFactory.CreateAsyncScope();
                var handler = scope.ServiceProvider.GetRequiredService<BookingEventHandler>();
                await handler.HandleAsync(result, stoppingToken);

                // Only advance after SQL succeeded or the inbox confirmed a replay.
                stoppingToken.ThrowIfCancellationRequested();
                consumer.Commit(result);
                logger.LogInformation("Committed progress after {TopicPartitionOffset}", result.TopicPartitionOffset);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal shutdown interrupts the blocking Consume call.
        }
        finally
        {
            // Leave the group before disposing the client so partitions can be reassigned.
            consumer.Close();
            logger.LogInformation("Dispatch consumer closed");
        }
    }
}
