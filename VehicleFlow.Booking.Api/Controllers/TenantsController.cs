using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehicleFlow.Booking.Api.Data;
using VehicleFlow.Booking.Api.Dtos;

namespace VehicleFlow.Booking.Api.Controllers;

[ApiController]
[Route("api/tenants")]
public class TenantsController : ControllerBase
{
    private readonly BookingDbContext _dbContext;

    public TenantsController(BookingDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // Development tenant selection; restrict to the user's memberships when authentication is added.
    [HttpGet]
    public async Task<ActionResult<List<TenantResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var tenants = await _dbContext.Tenants
            .AsNoTracking()
            .OrderBy(t => t.Name)
            .Select(t => new TenantResponse { Id = t.Id, Name = t.Name })
            .ToListAsync(cancellationToken);

        return Ok(tenants);
    }
}
