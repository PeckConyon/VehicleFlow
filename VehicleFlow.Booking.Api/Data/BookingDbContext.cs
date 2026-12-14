using Microsoft.EntityFrameworkCore;
using VehicleFlow.Booking.Api.Entities;

namespace VehicleFlow.Booking.Api.Data;

public class BookingDbContext : DbContext
{
    public BookingDbContext(DbContextOptions<BookingDbContext> options) : base(options)
    {
    }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Entities.Booking> Bookings => Set<Entities.Booking>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.HasKey(m => m.Sequence);
            entity.Property(m => m.Sequence).UseIdentityColumn();
            entity.HasIndex(m => m.EventId).IsUnique();
            entity.HasIndex(m => new { m.TenantId, m.BookingId, m.AggregateVersion }).IsUnique();
            entity.HasIndex(m => m.Sequence).HasFilter("[PublishedAtUtc] IS NULL")
                .HasDatabaseName("IX_OutboxMessages_PendingSequence");
            entity.Property(m => m.EventType).IsRequired().HasMaxLength(100);
            entity.Property(m => m.Topic).IsRequired().HasMaxLength(249);
            entity.Property(m => m.MessageKey).IsRequired().HasMaxLength(73);
            entity.Property(m => m.Payload).IsRequired();
            entity.Property(m => m.AttemptCount).HasDefaultValue(0);
            entity.Property(m => m.LastError).HasMaxLength(1000);
            entity.ToTable("OutboxMessages", table =>
                table.HasCheckConstraint("CK_OutboxMessages_PayloadJson", "ISJSON([Payload]) = 1"));
        });

        modelBuilder.Entity<Tenant>(entity =>
        {
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Name)
                .IsRequired()
                .HasMaxLength(200);

            // Stable seed IDs are required for migrations; callers discover them through GET /api/tenants.
            entity.HasData(new
            {
                Id = new Guid("11111111-1111-1111-1111-111111111111"),
                Name = "Development Tenant"
            }, new
            {
                Id = new Guid("22222222-2222-2222-2222-222222222222"),
                Name = "Second Transport Company"
            });
        });

        modelBuilder.Entity<Entities.Booking>(entity =>
        {
            entity.HasKey(b => b.Id);
            entity.Property(b => b.PickupDescription).IsRequired().HasMaxLength(500);
            entity.Property(b => b.DropOffDescription).IsRequired().HasMaxLength(500);
            entity.Property(b => b.AgreedFare).HasPrecision(18, 2);
            entity.Property(b => b.Currency).IsRequired().HasMaxLength(3).IsUnicode(false);
            entity.Property(b => b.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(b => b.RowVersion).IsRowVersion();
            entity.Property(b => b.AggregateVersion).HasDefaultValue(1L);
            entity.HasIndex(b => new { b.TenantId, b.PlannedStartUtc });

            entity.HasOne(b => b.Tenant)
                .WithMany()
                .HasForeignKey(b => b.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            // The composite foreign key prevents referencing another tenant's customer.
            entity.HasOne(b => b.Customer)
                .WithMany(c => c.Bookings)
                .HasForeignKey(b => new { b.TenantId, b.CustomerId })
                .HasPrincipalKey(c => new { c.TenantId, c.Id })
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable("Bookings", table =>
            {
                table.HasCheckConstraint("CK_Bookings_PositiveFare", "[AgreedFare] > 0");
                table.HasCheckConstraint("CK_Bookings_PlannedInterval", "[PlannedEndUtc] > [PlannedStartUtc]");
                table.HasCheckConstraint("CK_Bookings_Status",
                    "[Status] IN ('Created', 'Assigned', 'InProgress', 'Completed', 'Cancelled')");
            });
        });

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.HasAlternateKey(c => new { c.TenantId, c.Id });

            entity.Property(c => c.Name)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(c => c.RowVersion)
                .IsRowVersion();

            entity.HasOne(c => c.Tenant)
                .WithMany(t => t.Customers)
                .HasForeignKey(c => c.TenantId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
