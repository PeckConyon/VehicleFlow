using System.ComponentModel.DataAnnotations;

namespace VehicleFlow.Booking.Api.Dtos;

public record CreateBookingRequest : IValidatableObject
{
    public required Guid CustomerId { get; init; }

    [Required, StringLength(500)]
    public required string PickupDescription { get; init; }

    [Required, StringLength(500)]
    public required string DropOffDescription { get; init; }

    public required DateTime PlannedStartUtc { get; init; }
    public required DateTime PlannedEndUtc { get; init; }
    public required decimal AgreedFare { get; init; }

    [Required, RegularExpression("^NZD$", ErrorMessage = "Only NZD is supported currently.")]
    public string Currency { get; init; } = "NZD";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CustomerId == Guid.Empty)
            yield return new("A customer ID is required.", [nameof(CustomerId)]);

        if (PlannedStartUtc == default || PlannedStartUtc.Kind != DateTimeKind.Utc)
            yield return new("Provide a UTC start time ending in Z.", [nameof(PlannedStartUtc)]);

        if (PlannedEndUtc == default || PlannedEndUtc.Kind != DateTimeKind.Utc)
            yield return new("Provide a UTC end time ending in Z.", [nameof(PlannedEndUtc)]);

        if (PlannedEndUtc <= PlannedStartUtc)
            yield return new("End time must be after start time.", [nameof(PlannedEndUtc)]);

        if (AgreedFare <= 0 || AgreedFare > 9999999999999999.99m)
            yield return new("Fare must be positive and fit decimal(18,2).", [nameof(AgreedFare)]);
        else if (decimal.Round(AgreedFare, 2) != AgreedFare)
            yield return new("Fare must have at most two decimal places.", [nameof(AgreedFare)]);
    }
}
