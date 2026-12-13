using Microsoft.EntityFrameworkCore;
using VehicleFlow.Booking.Api.Data;
using VehicleFlow.Booking.Api.Dtos;
using VehicleFlow.Booking.Api.Entities;

namespace VehicleFlow.Booking.Api.Services;

public class CustomerService(BookingDbContext dbContext) : ICustomerService
{
    public async Task<CustomerResponse?> CreateAsync(Guid tenantId, CreateCustomerRequest request, CancellationToken cancellationToken)
    {
        if (!await dbContext.Tenants.AnyAsync(t => t.Id == tenantId, cancellationToken))
        {
            return null;
        }

        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = request.Name.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };

        dbContext.Customers.Add(customer);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new CustomerResponse
        {
            Id = customer.Id,
            Name = customer.Name,
            CreatedAtUtc = customer.CreatedAtUtc
        };
        return response;
    }

    public async Task<CustomerResponse?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken cancellationToken)
    {
        var customer = await dbContext.Customers
            .AsNoTracking()
            .Where(c => c.Id == id && c.TenantId == tenantId)
            .Select(c => new CustomerResponse
            {
                Id = c.Id,
                Name = c.Name,
                CreatedAtUtc = DateTime.SpecifyKind(c.CreatedAtUtc, DateTimeKind.Utc)
            })
            .SingleOrDefaultAsync(cancellationToken);

        return customer;
    }

    public async Task<List<CustomerResponse>?> GetAllAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Tenants.AnyAsync(t => t.Id == tenantId, cancellationToken))
            return null;

        var customers = await dbContext.Customers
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

        return customers;
    }
}
