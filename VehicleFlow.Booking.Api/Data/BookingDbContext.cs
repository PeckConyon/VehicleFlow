using Microsoft.EntityFrameworkCore;

namespace VehicleFlow.Booking.Api.Data;

public class BookingDbContext : DbContext
{
    public BookingDbContext(DbContextOptions<BookingDbContext> options) : base(options)
    {
    }
}