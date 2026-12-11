using System.Text.Json;
using VehicleFlow.Booking.Api.Events;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehicleFlow.Booking.Api.Data;
using VehicleFlow.Booking.Api.Dtos;
using VehicleFlow.Booking.Api.Entities;
using BookingEntity = VehicleFlow.Booking.Api.Entities.Booking;

namespace VehicleFlow.Booking.Api.Controllers;

[ApiController]
[Route("api/tenants/{tenantId:guid}/bookings")]
public class BookingsController : ControllerBase
{
    private readonly BookingDbContext _dbContext;

    public BookingsController(BookingDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpPost]
    public async Task<ActionResult<BookingResponse>> Create(
        [FromRoute] Guid tenantId, CreateBookingRequest request, CancellationToken cancellationToken)
    {
        var customerExists = await _dbContext.Customers.AnyAsync(
            c => c.Id == request.CustomerId && c.TenantId == tenantId, cancellationToken);
        if (!customerExists)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Customer not found.");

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

        var eventId = Guid.NewGuid();
        var requestId = HttpContext.TraceIdentifier;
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
            EventType: "BookingCreated",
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

        _dbContext.OutboxMessages.Add(new OutboxMessage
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
        });

        _dbContext.Bookings.Add(booking);
        // SQL Server executes this single SaveChanges call in a transaction:
        // either both inserts commit, or neither does.
        await _dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { tenantId, id = booking.Id }, ToResponse(booking));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BookingResponse>> GetById([FromRoute] Guid tenantId, Guid id, CancellationToken cancellationToken)
    {
        var booking = await _dbContext.Bookings.AsNoTracking()
            .SingleOrDefaultAsync(b => b.TenantId == tenantId && b.Id == id, cancellationToken);

        if (booking is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Booking not found.");

        return Ok(ToResponse(booking));
    }

    [HttpGet]
    public async Task<ActionResult<List<BookingResponse>>> GetAll(
        [FromRoute] Guid tenantId, CancellationToken cancellationToken,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20)
    {
        var offset = ((long)page - 1) * pageSize;
        if (offset > int.MaxValue)
        {
            ModelState.AddModelError(nameof(page), "Requested page is too large.");
            return ValidationProblem(ModelState);
        }

        if (!await _dbContext.Tenants.AnyAsync(t => t.Id == tenantId, cancellationToken))
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Tenant not found.");

        var bookings = await _dbContext.Bookings.AsNoTracking()
            .Where(b => b.TenantId == tenantId)
            .OrderByDescending(b => b.CreatedAtUtc)
            .ThenBy(b => b.Id)
            .Skip((int)offset)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return Ok(bookings.Select(ToResponse).ToList());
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
