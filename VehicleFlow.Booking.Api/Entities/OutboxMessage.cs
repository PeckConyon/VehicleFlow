namespace VehicleFlow.Booking.Api.Entities;

public class OutboxMessage
{
    public long Sequence { get; set; }
    public Guid EventId { get; set; }
    public Guid TenantId { get; set; }
    public Guid BookingId { get; set; }
    public long AggregateVersion { get; set; }
    public required string EventType { get; set; }
    public int SchemaVersion { get; set; }
    public required string Topic { get; set; }
    public required string MessageKey { get; set; }
    public required string Payload { get; set; }
    public DateTime OccurredAtUtc { get; set; }
    public DateTime? PublishedAtUtc { get; set; }
}
