namespace VehicleFlow.Booking.Api.Events;

public record BookingEventEnvelope<T>(
    Guid EventId,
    string EventType,
    int SchemaVersion,
    DateTime OccurredAtUtc,
    Guid TenantId,
    Guid BookingId,
    long AggregateVersion,
    string CorrelationId,
    string CausationId,
    T Data);

public record BookingCreatedData(
    Guid CustomerId,
    string PickupDescription,
    string DropOffDescription,
    DateTime PlannedStartUtc,
    DateTime PlannedEndUtc,
    decimal AgreedFare,
    string Currency,
    Guid[] NotificationRecipientUserIds);
