using Microsoft.Extensions.Options;
using VehicleFlow.Booking.Api.Messaging;
using VehicleFlow.Booking.Api.Options;

namespace VehicleFlow.Booking.Api.Workers;

public sealed class OutboxPublisherWorker(
    IServiceScopeFactory scopes,
    IOptions<OutboxOptions> options,
    ILogger<OutboxPublisherWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var publisher = scope.ServiceProvider.GetRequiredService<OutboxPublisher>();

                if (await publisher.PublishNextAsync(stoppingToken))
                    continue;
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError("Outbox polling failed ({ErrorType}).",
                    ex.GetType().Name);
            }

            await Task.Delay(settings.PollInterval, stoppingToken);
        }
    }
}
