using VehicleFlow.Booking.Api.Dtos;

namespace VehicleFlow.Booking.Api.Services;

public interface IBookingService
{
    Task<BookingResponse?> CreateAsync(Guid tenantId, CreateBookingRequest request, string requestId, CancellationToken cancellationToken);
    Task<BookingResponse?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken cancellationToken);
    Task<List<BookingResponse>?> GetAllAsync(Guid tenantId, int offset, int pageSize, CancellationToken cancellationToken);
}
