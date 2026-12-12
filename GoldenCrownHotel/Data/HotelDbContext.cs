using GoldenCrownHotel.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace GoldenCrownHotel.Data;

public class HotelDbContext : IdentityDbContext<ApplicationUser>
{
    public HotelDbContext(DbContextOptions<HotelDbContext> options) : base(options)
    {
    }

    public DbSet<RoomType> RoomTypes => Set<RoomType>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<HousekeepingTask> HousekeepingTasks => Set<HousekeepingTask>();
    public DbSet<Setting> Settings => Set<Setting>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // PostgreSQL maps DateTime to "timestamp with time zone" by default, but the
        // hotel domain works with local, unspecified timestamps (booking times, notes,
        // audit stamps). Store them as "timestamp without time zone" and normalise the
        // DateTime.Kind to Unspecified so Npgsql accepts values coming from Identity,
        // seed data or any caller that used DateTime.UtcNow / DateTime.Today.
        var unspecifiedConverter = new ValueConverter<DateTime, DateTime>(
            value => DateTime.SpecifyKind(value, DateTimeKind.Unspecified),
            value => DateTime.SpecifyKind(value, DateTimeKind.Unspecified));

        var nullableUnspecifiedConverter = new ValueConverter<DateTime?, DateTime?>(
            value => value.HasValue
                ? DateTime.SpecifyKind(value.Value, DateTimeKind.Unspecified)
                : value,
            value => value.HasValue
                ? DateTime.SpecifyKind(value.Value, DateTimeKind.Unspecified)
                : value);

        foreach (var entityType in builder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(DateTime))
                {
                    property.SetColumnType("timestamp without time zone");
                    property.SetValueConverter(unspecifiedConverter);
                }
                else if (property.ClrType == typeof(DateTime?))
                {
                    property.SetColumnType("timestamp without time zone");
                    property.SetValueConverter(nullableUnspecifiedConverter);
                }
            }
        }

        builder.Entity<Room>(entity =>
        {
            entity.HasIndex(r => r.RoomNumber).IsUnique();
            entity.HasOne(r => r.RoomType)
                .WithMany(t => t.Rooms)
                .HasForeignKey(r => r.RoomTypeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Reservation>(entity =>
        {
            entity.HasIndex(r => r.Reference).IsUnique();
            entity.HasIndex(r => new { r.CheckInDate, r.CheckOutDate });
            entity.HasOne(r => r.Customer)
                .WithMany(c => c.Reservations)
                .HasForeignKey(r => r.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(r => r.Room)
                .WithMany(room => room.Reservations)
                .HasForeignKey(r => r.RoomId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.Property(r => r.RoomRate).HasPrecision(12, 2);
            entity.Property(r => r.TaxAmount).HasPrecision(12, 2);
            entity.Property(r => r.TotalAmount).HasPrecision(12, 2);
            entity.Ignore(r => r.Nights);
            entity.Ignore(r => r.AmountPaid);
            entity.Ignore(r => r.Balance);
        });

        builder.Entity<Payment>(entity =>
        {
            entity.HasIndex(p => p.PaymentNumber).IsUnique();
            entity.Property(p => p.Amount).HasPrecision(12, 2);
            entity.HasOne(p => p.Reservation)
                .WithMany(r => r.Payments)
                .HasForeignKey(p => p.ReservationId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.Ignore(p => p.StatusLabel);
        });

        builder.Entity<HousekeepingTask>(entity =>
        {
            entity.HasOne(t => t.Room)
                .WithMany()
                .HasForeignKey(t => t.RoomId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.Ignore(t => t.IsOverdue);
        });

        builder.Entity<Setting>(entity =>
        {
            entity.HasIndex(s => s.Key).IsUnique();
        });

        builder.Entity<Customer>(entity =>
        {
            entity.Ignore(c => c.FullName);
            entity.Ignore(c => c.Initials);
            entity.HasIndex(c => c.Phone);
        });
    }
}
