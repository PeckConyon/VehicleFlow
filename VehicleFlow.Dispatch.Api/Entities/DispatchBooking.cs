namespace VehicleFlow.Dispatch.Api.Entities;

public sealed class DispatchBooking
{
    public Guid TenantId { get; init; }
    public Guid BookingId { get; init; }
    public Guid CustomerId { get; init; }
    public required string PickupDescription { get; init; }
    public required string DropOffDescription { get; init; }
    public DateTime PlannedStartUtc { get; init; }
    public DateTime PlannedEndUtc { get; init; }
    public decimal AgreedFare { get; init; }
    public required string Currency { get; init; }
    public long AggregateVersion { get; init; }
    public string Status { get; init; } = "ReadyForDispatch";
}
