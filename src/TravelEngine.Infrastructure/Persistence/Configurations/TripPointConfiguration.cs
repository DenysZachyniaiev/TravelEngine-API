using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TravelEngine.Domain.Entities;

namespace TravelEngine.Infrastructure.Persistence.Configurations;

internal sealed class TripPointConfiguration : IEntityTypeConfiguration<TripPoint>
{
    public void Configure(EntityTypeBuilder<TripPoint> builder)
    {
        builder.ToTable("trip_points", table =>
        {
            table.HasCheckConstraint(
                "ck_trip_points_order",
                "point_order >= 0");
        });

        builder.HasKey(point => point.Id)
            .HasName("pk_trip_points");

        builder.Property(point => point.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(point => point.TripId)
            .HasColumnName("trip_id")
            .IsRequired();

        builder.Property(point => point.PlaceId)
            .HasColumnName("place_id")
            .IsRequired();

        builder.Property(point => point.Order)
            .HasColumnName("point_order")
            .IsRequired();

        builder.HasIndex(point => new { point.TripId, point.Order })
            .HasDatabaseName("ix_trip_points_trip_id_point_order");

        builder.HasIndex(point => point.PlaceId)
            .HasDatabaseName("ix_trip_points_place_id");

        builder.HasOne(point => point.Place)
            .WithMany()
            .HasForeignKey(point => point.PlaceId)
            .HasConstraintName("fk_trip_points_places")
            .OnDelete(DeleteBehavior.NoAction)
            .IsRequired();
    }
}
