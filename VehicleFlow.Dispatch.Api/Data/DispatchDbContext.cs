using Microsoft.EntityFrameworkCore;
using VehicleFlow.Dispatch.Api.Entities;

namespace VehicleFlow.Dispatch.Api.Data;

public sealed class DispatchDbContext(DbContextOptions<DispatchDbContext> options) : DbContext(options)
{
    public DbSet<DispatchBooking> DispatchBookings => Set<DispatchBooking>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DispatchBooking>(entity =>
        {
            entity.HasKey(b => new { b.TenantId, b.BookingId });
            entity.Property(b => b.PickupDescription).HasMaxLength(500);
            entity.Property(b => b.DropOffDescription).HasMaxLength(500);
            entity.Property(b => b.Currency).HasMaxLength(3).IsUnicode(false);
            entity.Property(b => b.AgreedFare).HasPrecision(18, 2);
            entity.Property(b => b.Status).HasMaxLength(32);
        });

        modelBuilder.Entity<InboxMessage>(entity =>
        {
            // Re-publishing the same event may give it a different Kafka offset.
            entity.HasKey(m => new { m.ConsumerName, m.TenantId, m.EventId });
            entity.Property(m => m.ConsumerName).HasMaxLength(100);
            entity.Property(m => m.Topic).HasMaxLength(249);
            entity.Property(m => m.EventType).HasMaxLength(100);
            entity.Property(m => m.Disposition).HasMaxLength(32);
        });
    }
}
