namespace VehicleFlow.Booking.Api.Entities;

public class Customer
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Tenant Tenant { get; set; } = null!;
    public required string Name { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public byte[] RowVersion { get; set; } = [];
}
