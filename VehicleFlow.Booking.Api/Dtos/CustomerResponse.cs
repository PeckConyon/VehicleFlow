namespace VehicleFlow.Booking.Api.Dtos;

public record CustomerResponse
{
    public Guid Id { get; init; }
    public required string Name { get; init; }
    public DateTime CreatedAtUtc { get; init; }
}
