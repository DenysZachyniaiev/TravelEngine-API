using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TravelEngine.Domain.Entities;

namespace TravelEngine.Infrastructure.Persistence.Configurations;

internal sealed class TripSegmentConfiguration : IEntityTypeConfiguration<TripSegment>
{
    public void Configure(EntityTypeBuilder<TripSegment> builder)
    {
        builder.ToTable("trip_segments", table =>
        {
            table.HasCheckConstraint(
                "ck_trip_segments_endpoints",
                "start_point_id <> end_point_id");

            table.HasCheckConstraint(
                "ck_trip_segments_transport_type",
                "transport_type BETWEEN 1 AND 8");

            table.HasCheckConstraint(
                "ck_trip_segments_distance",
                "distance_meters >= 0 " +
                "AND distance_meters < 'Infinity'::double precision");

            table.HasCheckConstraint(
                "ck_trip_segments_route_geometry",
                "route_geometry IS NULL OR (" +
                "distance_meters IS NOT NULL " +
                "AND length(btrim(route_geometry)) > 0)");
        });

        builder.HasKey(segment => segment.Id)
            .HasName("pk_trip_segments");

        builder.Property(segment => segment.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(segment => segment.TripId)
            .HasColumnName("trip_id")
            .IsRequired();

        builder.Property(segment => segment.StartPointId)
            .HasColumnName("start_point_id")
            .IsRequired();

        builder.Property(segment => segment.EndPointId)
            .HasColumnName("end_point_id")
            .IsRequired();

        builder.Property(segment => segment.TransportType)
            .HasColumnName("transport_type")
            .HasConversion<int>()
            .IsRequired();

        builder.Property(segment => segment.DistanceMeters)
            .HasColumnName("distance_meters");

        builder.Property(segment => segment.RouteGeometry)
            .HasColumnName("route_geometry")
            .HasColumnType("text");

        builder.HasIndex(segment => segment.TripId)
            .HasDatabaseName("ix_trip_segments_trip_id");

        builder.HasIndex(segment => segment.StartPointId)
            .HasDatabaseName("ix_trip_segments_start_point_id")
            .IsUnique();

        builder.HasIndex(segment => segment.EndPointId)
            .HasDatabaseName("ix_trip_segments_end_point_id")
            .IsUnique();

        builder.HasOne(segment => segment.StartPoint)
            .WithMany()
            .HasForeignKey(segment => segment.StartPointId)
            .HasConstraintName("fk_trip_segments_start_points")
            .OnDelete(DeleteBehavior.ClientCascade)
            .IsRequired();

        builder.HasOne(segment => segment.EndPoint)
            .WithMany()
            .HasForeignKey(segment => segment.EndPointId)
            .HasConstraintName("fk_trip_segments_end_points")
            .OnDelete(DeleteBehavior.ClientCascade)
            .IsRequired();
    }
}
