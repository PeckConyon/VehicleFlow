namespace VehicleFlow.Contracts.Events.Bookings;

public record BookingCreatedData(
    Guid CustomerId,
    string PickupDescription,
    string DropOffDescription,
    DateTime PlannedStartUtc,
    DateTime PlannedEndUtc,
    decimal AgreedFare,
    string Currency,
    Guid[] NotificationRecipientUserIds);
