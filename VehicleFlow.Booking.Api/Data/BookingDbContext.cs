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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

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

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.HasKey(c => c.Id);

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
