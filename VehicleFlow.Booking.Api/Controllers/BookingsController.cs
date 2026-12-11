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

        _dbContext.Bookings.Add(booking);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { tenantId, id = booking.Id }, ToResponse(booking));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BookingResponse>> GetById(
        [FromRoute] Guid tenantId, Guid id, CancellationToken cancellationToken)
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
