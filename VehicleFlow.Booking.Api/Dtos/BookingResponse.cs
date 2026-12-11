namespace VehicleFlow.Booking.Api.Dtos;

public record BookingResponse
{
    public Guid Id { get; init; }
    public Guid CustomerId { get; init; }
    public required string PickupDescription { get; init; }
    public required string DropOffDescription { get; init; }
    public DateTime PlannedStartUtc { get; init; }
    public DateTime PlannedEndUtc { get; init; }
    public decimal AgreedFare { get; init; }
    public required string Currency { get; init; }
    public required string Status { get; init; }
    public Guid? DriverId { get; init; }
    public Guid? VehicleId { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public required byte[] RowVersion { get; init; }
}
