using VehicleFlow.Booking.Api.Dtos;

namespace VehicleFlow.Booking.Api.Services;

public interface ICustomerService
{
    Task<CustomerResponse?> CreateAsync(Guid tenantId, CreateCustomerRequest request, CancellationToken cancellationToken);
    Task<CustomerResponse?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken cancellationToken);
    Task<List<CustomerResponse>?> GetAllAsync(Guid tenantId, CancellationToken cancellationToken);
}
