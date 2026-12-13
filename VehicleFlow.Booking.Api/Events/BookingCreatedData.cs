namespace VehicleFlow.Booking.Api.Events;

/// <summary>Describes one booking change and carries its business data.</summary>
/// <typeparam name="T">The data shape for this event, such as BookingCreatedData.</typeparam>
/// <param name="EventId">Identifies this occurrence. A retry of E001 still carries E001.</param>
/// <param name="EventType">What happened, for example BookingCreated.</param>
/// <param name="SchemaVersion">Which JSON format should the consumer read? A new fare structure could require format 2.</param>
/// <param name="OccurredAtUtc">When the change happened, even if publication happens later.</param>
/// <param name="TenantId">Organization that owns the booking.</param>
/// <param name="BookingId">The same trip ID across creation, assignment and completion.</param>
/// <param name="AggregateVersion">Which change to this booking? Creation is 1, assignment would be 2, even if both use schema 1.</param>
/// <param name="CorrelationId">Which workflow are we tracing? Related events inherit the starting request ID, e.g. R100.</param>
/// <param name="CausationId">What directly triggered this event? R100 for creation, E001 for an event caused by E001.</param>
/// <param name="Data">Snapshot of the business details at the time of the change.</param>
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
