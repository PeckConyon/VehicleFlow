namespace VehicleFlow.Booking.Api.Entities;

public class Booking
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Tenant Tenant { get; set; } = null!;
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public required string PickupDescription { get; set; }
    public required string DropOffDescription { get; set; }
    public DateTime PlannedStartUtc { get; set; }
    public DateTime PlannedEndUtc { get; set; }
    public decimal AgreedFare { get; set; }
    public string Currency { get; set; } = "NZD";
    public BookingStatus Status { get; set; } = BookingStatus.Created;
    // Relationships will be configured when Driver and Vehicle entities are introduced.
    public Guid? DriverId { get; set; }
    public Guid? VehicleId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public long AggregateVersion { get; set; } = 1;
    public byte[] RowVersion { get; set; } = [];
}
