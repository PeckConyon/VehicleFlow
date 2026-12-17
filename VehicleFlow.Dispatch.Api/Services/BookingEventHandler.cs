using System.Text.Json;
using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;
using VehicleFlow.Contracts.Events.Bookings;
using VehicleFlow.Dispatch.Api.Data;
using VehicleFlow.Dispatch.Api.Entities;

namespace VehicleFlow.Dispatch.Api.Services;

public sealed class BookingEventHandler(DispatchDbContext db)
{
    // Stable across restarts, replicas and changes to the Kafka group name.
    private const string ConsumerName = "Dispatch";

    public async Task HandleAsync(ConsumeResult<string, string> result, CancellationToken token)
    {
        var json = result.Message.Value ?? throw new InvalidDataException("Missing booking event.");
        var envelope = JsonSerializer.Deserialize<BookingEventEnvelope<BookingCreatedData>>(
            json, JsonSerializerOptions.Web);

        if (envelope is not { EventType: BookingEventTypes.BookingCreated, SchemaVersion: 1, AggregateVersion: 1 }
            || envelope.TenantId == Guid.Empty || envelope.BookingId == Guid.Empty
            || envelope.EventId == Guid.Empty
            || result.Message.Key != $"{envelope.TenantId}:{envelope.BookingId}")
        {
            throw new InvalidDataException("Invalid or unsupported booking event or partition key.");
        }

        // SQL may have succeeded just before a crash or failed Kafka commit.
        var alreadyProcessed = await db.InboxMessages.AnyAsync(m =>
            m.ConsumerName == ConsumerName && m.TenantId == envelope.TenantId
            && m.EventId == envelope.EventId, token);

        if (alreadyProcessed)
        {
            return;
        }

        var data = envelope.Data;
        if (data is null || data.CustomerId == Guid.Empty
            || string.IsNullOrWhiteSpace(data.PickupDescription)
            || string.IsNullOrWhiteSpace(data.DropOffDescription)
            || data.PlannedStartUtc.Kind != DateTimeKind.Utc || data.PlannedEndUtc.Kind != DateTimeKind.Utc
            || data.PlannedEndUtc <= data.PlannedStartUtc || data.AgreedFare < 0
            || data.Currency is not { Length: 3 })
        {
            throw new InvalidDataException("Invalid BookingCreated data.");
        }

        // A second creation event must never reset an existing dispatch booking.
        var exists = await db.DispatchBookings.AnyAsync(b =>
            b.TenantId == envelope.TenantId && b.BookingId == envelope.BookingId, token);

        if (!exists)
        {
            db.DispatchBookings.Add(new DispatchBooking
            {
                TenantId = envelope.TenantId,
                BookingId = envelope.BookingId,
                AggregateVersion = envelope.AggregateVersion,
                CustomerId = data.CustomerId,
                PickupDescription = data.PickupDescription,
                DropOffDescription = data.DropOffDescription,
                PlannedStartUtc = data.PlannedStartUtc,
                PlannedEndUtc = data.PlannedEndUtc,
                AgreedFare = data.AgreedFare,
                Currency = data.Currency
            });
        }

        db.InboxMessages.Add(new InboxMessage
        {
            ConsumerName = ConsumerName,
            TenantId = envelope.TenantId,
            EventId = envelope.EventId,
            BookingId = envelope.BookingId,
            EventType = envelope.EventType,
            Topic = result.Topic,
            Partition = result.Partition.Value,
            Offset = result.Offset.Value,
            ProcessedAtUtc = DateTime.UtcNow,
            Disposition = exists ? "Ignored" : "Applied"
        });

        // EF Core uses one SQL transaction for both inserts. Any failure prevents Commit(result).
        await db.SaveChangesAsync(token);
    }
}
