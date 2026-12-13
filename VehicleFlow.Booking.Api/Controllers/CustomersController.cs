using Microsoft.AspNetCore.Mvc;
using VehicleFlow.Booking.Api.Dtos;
using VehicleFlow.Booking.Api.Services;

namespace VehicleFlow.Booking.Api.Controllers;

[ApiController]
[Route("api/tenants/{tenantId:guid}/customers")]
public class CustomersController(ICustomerService customerService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<CustomerResponse>> Create(
        [FromRoute] Guid tenantId, CreateCustomerRequest request, CancellationToken cancellationToken)
    {
        var result = await customerService.CreateAsync(
            tenantId, request, cancellationToken);
        if (result is null)
            return NotFound();

        return CreatedAtAction(nameof(GetById), new { tenantId, id = result.Id }, result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CustomerResponse>> GetById(
        [FromRoute] Guid tenantId, Guid id, CancellationToken cancellationToken)
    {
        var result = await customerService.GetByIdAsync(tenantId, id, cancellationToken);
        if (result is null)
            return NotFound();

        return Ok(result);
    }

    [HttpGet]
    public async Task<ActionResult<List<CustomerResponse>>> GetAll(
        [FromRoute] Guid tenantId, CancellationToken cancellationToken)
    {
        var results = await customerService.GetAllAsync(tenantId, cancellationToken);
        if (results is null)
            return NotFound();

        return Ok(results);
    }
}
