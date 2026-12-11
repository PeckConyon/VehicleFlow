using System.ComponentModel.DataAnnotations;

namespace VehicleFlow.Booking.Api.Dtos;

public record CreateCustomerRequest
{
    [Required]
    [StringLength(200)]
    public required string Name { get; init; }
}
