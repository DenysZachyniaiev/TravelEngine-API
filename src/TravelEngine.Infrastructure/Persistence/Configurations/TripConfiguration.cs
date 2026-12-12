using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TravelEngine.Domain.Entities;
using TravelEngine.Infrastructure.Identity;

namespace TravelEngine.Infrastructure.Persistence.Configurations;

internal sealed class TripConfiguration : IEntityTypeConfiguration<Trip>
{
    public void Configure(EntityTypeBuilder<Trip> builder)
    {
        builder.ToTable("trips", table =>
        {
            table.HasCheckConstraint(
                "ck_trips_name",
                "length(btrim(name)) > 0");

            table.HasCheckConstraint(
                "ck_trips_date_range",
                "end_date >= start_date");
        });

        builder.HasKey(trip => trip.Id)
            .HasName("pk_trips");

        builder.Property(trip => trip.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(trip => trip.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(trip => trip.Name)
            .HasColumnName("name")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(trip => trip.Description)
            .HasColumnName("description")
            .HasMaxLength(2000);

        builder.Property(trip => trip.StartDate)
            .HasColumnName("start_date")
            .HasColumnType("date")
            .IsRequired();

        builder.Property(trip => trip.EndDate)
            .HasColumnName("end_date")
            .HasColumnType("date")
            .IsRequired();

        builder.Property(trip => trip.CreatedAtUtc)
            .HasColumnName("created_at_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(trip => trip.UpdatedAtUtc)
            .HasColumnName("updated_at_utc")
            .HasColumnType("timestamp with time zone");

        builder.Property(trip => trip.ConcurrencyStamp)
            .HasColumnName("concurrency_stamp")
            .IsConcurrencyToken()
            .ValueGeneratedNever()
            .IsRequired();

        builder.HasIndex(trip => new { trip.UserId, trip.StartDate })
            .HasDatabaseName("ix_trips_user_id_start_date");

        builder.HasMany(trip => trip.Points)
            .WithOne()
            .HasForeignKey(point => point.TripId)
            .HasConstraintName("fk_trip_points_trips")
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();

        builder.HasMany(trip => trip.Segments)
            .WithOne()
            .HasForeignKey(segment => segment.TripId)
            .HasConstraintName("fk_trip_segments_trips")
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();

        builder.Navigation(trip => trip.Points)
            .HasField("_points")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Navigation(trip => trip.Segments)
            .HasField("_segments")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(trip => trip.UserId)
            .HasConstraintName("fk_trips_users")
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();
    }
}
