using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using VehicleFlow.Booking.Api.Dtos;
using VehicleFlow.Booking.Api.Services;

namespace VehicleFlow.Booking.Api.Controllers;

[ApiController]
[Route("api/tenants/{tenantId:guid}/bookings")]
public class BookingsController(IBookingService bookingService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<BookingResponse>> Create(
        [FromRoute] Guid tenantId, CreateBookingRequest request, CancellationToken cancellationToken)
    {
        var result = await bookingService.CreateAsync(
            tenantId, request, HttpContext.TraceIdentifier, cancellationToken);
        if (result is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Customer not found.");

        return CreatedAtAction(nameof(GetById), new { tenantId, id = result.Id }, result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BookingResponse>> GetById(
        [FromRoute] Guid tenantId, Guid id, CancellationToken cancellationToken)
    {
        var result = await bookingService.GetByIdAsync(tenantId, id, cancellationToken);
        if (result is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Booking not found.");

        return Ok(result);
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

        var results = await bookingService.GetAllAsync(tenantId, (int)offset, pageSize, cancellationToken);
        if (results is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Tenant not found.");

        return Ok(results);
    }
}
