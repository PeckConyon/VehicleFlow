using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehicleFlow.Booking.Api.Data;
using VehicleFlow.Booking.Api.Dtos;
using VehicleFlow.Booking.Api.Entities;

namespace VehicleFlow.Booking.Api.Controllers;

[ApiController]
[Route("api/tenants/{tenantId:guid}/customers")]
public class CustomersController : ControllerBase
{
    private readonly BookingDbContext _dbContext;

    public CustomersController(BookingDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpPost]
    public async Task<ActionResult<CustomerResponse>> Create(
        [FromRoute] Guid tenantId, CreateCustomerRequest request, CancellationToken cancellationToken)
    {
        if (!await _dbContext.Tenants.AnyAsync(t => t.Id == tenantId, cancellationToken))
        {
            return NotFound();
        }

        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = request.Name.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };

        _dbContext.Customers.Add(customer);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var response = new CustomerResponse
        {
            Id = customer.Id,
            Name = customer.Name,
            CreatedAtUtc = customer.CreatedAtUtc
        };

        return CreatedAtAction(nameof(GetById), new { tenantId, id = customer.Id }, response);
    }

    [HttpGet]
    public async Task<ActionResult<List<CustomerResponse>>> GetAll(
        [FromRoute] Guid tenantId, CancellationToken cancellationToken)
    {
        if (!await _dbContext.Tenants.AnyAsync(t => t.Id == tenantId, cancellationToken))
        {
            return NotFound();
        }

        var customers = await _dbContext.Customers
            .AsNoTracking()
            .Where(c => c.TenantId == tenantId)
            .OrderBy(c => c.Name)
            .ThenBy(c => c.Id)
            .Select(c => new CustomerResponse
            {
                Id = c.Id,
                Name = c.Name,
                CreatedAtUtc = DateTime.SpecifyKind(c.CreatedAtUtc, DateTimeKind.Utc)
            })
            .ToListAsync(cancellationToken);

        return Ok(customers);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CustomerResponse>> GetById(
        [FromRoute] Guid tenantId, Guid id, CancellationToken cancellationToken)
    {
        var customer = await _dbContext.Customers
            .AsNoTracking()
            .Where(c => c.Id == id && c.TenantId == tenantId)
            .Select(c => new CustomerResponse
            {
                Id = c.Id,
                Name = c.Name,
                CreatedAtUtc = DateTime.SpecifyKind(c.CreatedAtUtc, DateTimeKind.Utc)
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (customer is null)
        {
            return NotFound();
        }

        return Ok(customer);
    }
}
