namespace VehicleFlow.Booking.Api.Dtos;

public record TenantResponse
{
    public Guid Id { get; init; }
    public required string Name { get; init; }
}
