namespace VehicleFlow.Booking.Api.Entities;

public class Tenant
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public ICollection<Customer> Customers { get; set; } = new List<Customer>();
}
