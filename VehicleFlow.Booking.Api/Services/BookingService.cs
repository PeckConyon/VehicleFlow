using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using VehicleFlow.Booking.Api.Data;
using VehicleFlow.Booking.Api.Dtos;
using VehicleFlow.Booking.Api.Entities;
using VehicleFlow.Contracts.Events.Bookings;
using BookingEntity = VehicleFlow.Booking.Api.Entities.Booking;

namespace VehicleFlow.Booking.Api.Services;

public class BookingService(BookingDbContext dbContext) : IBookingService
{
    public async Task<BookingResponse?> CreateAsync(Guid tenantId, CreateBookingRequest request, string requestId, CancellationToken cancellationToken)
    {
        var customerExists = await dbContext.Customers.AnyAsync(
            c => c.Id == request.CustomerId && c.TenantId == tenantId, cancellationToken);
        if (!customerExists)
            return null;

        var booking = new BookingEntity
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = request.CustomerId,
            PickupDescription = request.PickupDescription.Trim(),
            DropOffDescription = request.DropOffDescription.Trim(),
            PlannedStartUtc = request.PlannedStartUtc,
            PlannedEndUtc = request.PlannedEndUtc,
            AgreedFare = request.AgreedFare,
            Currency = request.Currency,
            Status = BookingStatus.Created,
            CreatedAtUtc = DateTime.UtcNow
        };

        dbContext.OutboxMessages.Add(CreateOutboxMessage(booking, requestId));
        dbContext.Bookings.Add(booking);
        // SQL Server executes this single SaveChanges call in a transaction:
        // either both inserts commit, or neither does.
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToResponse(booking);
    }

    public async Task<BookingResponse?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken cancellationToken)
    {
        var booking = await dbContext.Bookings.AsNoTracking()
            .SingleOrDefaultAsync(b => b.TenantId == tenantId && b.Id == id, cancellationToken);

        return booking is null ? null : ToResponse(booking);
    }

    public async Task<List<BookingResponse>?> GetAllAsync(Guid tenantId, int offset, int pageSize, CancellationToken cancellationToken)
    {
        if (!await dbContext.Tenants.AnyAsync(t => t.Id == tenantId, cancellationToken))
            return null;

        var bookings = await dbContext.Bookings.AsNoTracking()
            .Where(b => b.TenantId == tenantId)
            .OrderByDescending(b => b.CreatedAtUtc)
            .ThenBy(b => b.Id)
            .Skip(offset)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return bookings.Select(ToResponse).ToList();
    }

    private static OutboxMessage CreateOutboxMessage(BookingEntity booking, string requestId)
    {
        var tenantId = booking.TenantId;
        var eventId = Guid.NewGuid();
        // Business facts captured now, so consumers do not need to query the Booking database.
        var eventData = new BookingCreatedData(
            // The customer this trip is booked for; this is not a login account.
            CustomerId: booking.CustomerId,
            // Human-readable pickup and destination addresses or descriptions.
            PickupDescription: booking.PickupDescription,
            DropOffDescription: booking.DropOffDescription,
            // Scheduled trip times in UTC, not the actual start/completion times.
            PlannedStartUtc: booking.PlannedStartUtc,
            PlannedEndUtc: booking.PlannedEndUtc,
            // The agreed price and its currency, for example 85.50 NZD.
            AgreedFare: booking.AgreedFare,
            Currency: booking.Currency,
            // Future notification recipients: validated user IDs captured when the event occurs.
            // Empty for now because authentication and user accounts are not implemented.
            NotificationRecipientUserIds: []);

        // Metadata that helps consumers interpret, trace, and safely process the business facts.
        var envelope = new BookingEventEnvelope<BookingCreatedData>(
            // Unique identity of this event. Reuse it on publishing retries to detect duplicates.
            EventId: eventId,
            // What happened; consumers use this to choose the appropriate event handler.
            EventType: BookingEventTypes.BookingCreated,
            // Version of the message format, not the booking. Changes when the contract evolves.
            SchemaVersion: 1,
            // When this business event occurred, not when Kafka eventually receives it.
            OccurredAtUtc: booking.CreatedAtUtc,
            // Organization that owns this booking; keeps consumer data scoped to its tenant.
            TenantId: tenantId,
            // The booking affected by this event; one booking can produce many distinct events.
            BookingId: booking.Id,
            // Business change sequence for this booking: creation is version 1.
            // Future state transitions must increment it; it is separate from SQL RowVersion.
            AggregateVersion: booking.AggregateVersion,
            // Groups related work across services. This HTTP request starts the workflow.
            CorrelationId: requestId,
            // Identifies the immediate cause. Here it is the same HTTP request;
            // an event-triggered action could instead use the triggering event's ID.
            CausationId: requestId,
            // The booking details constructed above, nested inside the message envelope.
            Data: eventData);

        return new OutboxMessage
        {
            EventId = eventId,
            TenantId = tenantId,
            BookingId = booking.Id,
            AggregateVersion = booking.AggregateVersion,
            EventType = envelope.EventType,
            SchemaVersion = envelope.SchemaVersion,
            Topic = "vehicleflow.booking-events.v1",
            MessageKey = $"{tenantId}:{booking.Id}",
            Payload = JsonSerializer.Serialize(envelope, JsonSerializerOptions.Web),
            OccurredAtUtc = envelope.OccurredAtUtc
        };
    }

    private static BookingResponse ToResponse(BookingEntity booking) => new()
    {
        Id = booking.Id,
        CustomerId = booking.CustomerId,
        PickupDescription = booking.PickupDescription,
        DropOffDescription = booking.DropOffDescription,
        PlannedStartUtc = DateTime.SpecifyKind(booking.PlannedStartUtc, DateTimeKind.Utc),
        PlannedEndUtc = DateTime.SpecifyKind(booking.PlannedEndUtc, DateTimeKind.Utc),
        AgreedFare = booking.AgreedFare,
        Currency = booking.Currency,
        Status = booking.Status.ToString(),
        DriverId = booking.DriverId,
        VehicleId = booking.VehicleId,
        CreatedAtUtc = DateTime.SpecifyKind(booking.CreatedAtUtc, DateTimeKind.Utc),
        RowVersion = booking.RowVersion
    };
}
