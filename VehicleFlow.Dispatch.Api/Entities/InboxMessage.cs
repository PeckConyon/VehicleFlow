namespace VehicleFlow.Dispatch.Api.Entities;

public sealed class InboxMessage
{
    public required string ConsumerName { get; init; }
    public Guid TenantId { get; init; }
    public Guid EventId { get; init; }
    public Guid BookingId { get; init; }
    public required string EventType { get; init; }
    public required string Topic { get; init; }
    public int Partition { get; init; }
    public long Offset { get; init; }
    public DateTime ProcessedAtUtc { get; init; }
    public required string Disposition { get; init; }
}
