using Confluent.Kafka;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VehicleFlow.Booking.Api.Data;
using VehicleFlow.Booking.Api.Options;

namespace VehicleFlow.Booking.Api.Messaging;

public sealed class OutboxPublisher(
    BookingDbContext db,
    IKafkaProducer producer,
    IOptions<OutboxOptions> options,
    ILogger<OutboxPublisher> logger)
{
    // True means the worker can immediately try the next event.
    public async Task<bool> PublishNextAsync(CancellationToken stoppingToken)
    {
        // Closing this physical session releases its lock. Disable transparent
        // reconnect so a lost session cannot silently continue without the lock.
        var connection = new SqlConnectionStringBuilder(db.Database.GetConnectionString())
        {
            Pooling = false,
            ConnectRetryCount = 0
        };
        db.Database.SetConnectionString(connection.ConnectionString);
        await db.Database.OpenConnectionAsync(stoppingToken);
        try
        {
            if (!await TryAcquireLockAsync(stoppingToken))
                return false;

            return await PublishOldestAsync(stoppingToken);
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    private async Task<bool> TryAcquireLockAsync(CancellationToken token)
    {
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = """
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock
                @Resource = 'VehicleFlow.Booking.OutboxPublisher',
                @LockMode = 'Exclusive',
                @LockOwner = 'Session',
                @LockTimeout = 0;
            SELECT @result;
            """;
        var result = (int)(await command.ExecuteScalarAsync(token))!;
        return result switch
        {
            >= 0 => true,
            -1 => false,
            _ => throw new InvalidOperationException($"SQL application lock failed ({result}).")
        };
    }

    private async Task<bool> PublishOldestAsync(CancellationToken stoppingToken)
    {
        // Check retry time after selecting the head so later events cannot pass it.
        var message = await db.OutboxMessages
            .Where(m => m.PublishedAtUtc == null)
            .OrderBy(m => m.Sequence)
            .FirstOrDefaultAsync(stoppingToken);

        if (message is null || message.NextAttemptAtUtc > DateTime.UtcNow)
            return false;

        message.AttemptCount++;
        message.LastAttemptAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(stoppingToken);

        // Once sending starts, allow a bounded drain on shutdown, including the SQL update.
        using var drain = new CancellationTokenSource();
        using var registration = stoppingToken.Register(() => drain.CancelAfter(options.Value.ShutdownGracePeriod));
        stoppingToken.ThrowIfCancellationRequested();

        try
        {
            await producer.PublishAsync(message.Topic, message.MessageKey, message.Payload, drain.Token);
        }
        catch (OperationCanceledException) when (drain.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            var seconds = Math.Min(60, 1 << Math.Min(message.AttemptCount, 6));
            message.NextAttemptAtUtc = DateTime.UtcNow.AddSeconds(seconds);
            message.LastError = ex is KafkaException kafka
                ? kafka.Error.Code.ToString()
                : ex.GetType().Name;
            logger.LogWarning("Event {EventId} attempt {Attempt} failed ({Error}). Retry in {Seconds}s.",
                message.EventId, message.AttemptCount, message.LastError, seconds);
            await db.SaveChangesAsync(drain.Token);
            return false;
        }

        // A crash before this save can cause redelivery with the same EventId.
        message.PublishedAtUtc = DateTime.UtcNow;
        message.NextAttemptAtUtc = null;
        message.LastError = null;
        await db.SaveChangesAsync(drain.Token);
        return true;
    }
}
