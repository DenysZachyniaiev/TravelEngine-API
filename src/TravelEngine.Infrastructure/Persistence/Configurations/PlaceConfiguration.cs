using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TravelEngine.Domain.Entities;
using TravelEngine.Infrastructure.Identity;

namespace TravelEngine.Infrastructure.Persistence.Configurations;

internal sealed class PlaceConfiguration : IEntityTypeConfiguration<Place>
{
    public void Configure(EntityTypeBuilder<Place> builder)
    {
        builder.ToTable("places", table =>
        {
            table.HasCheckConstraint(
                "ck_places_latitude",
                "latitude BETWEEN -90 AND 90");

            table.HasCheckConstraint(
                "ck_places_longitude",
                "longitude BETWEEN -180 AND 180");

            table.HasCheckConstraint(
                "ck_places_name",
                "length(btrim(name)) > 0");

            table.HasCheckConstraint(
                "ck_places_country_code",
                """country_code COLLATE "C" ~ '^[A-Z]{2}$'""");
        });

        builder.HasKey(place => place.Id)
            .HasName("pk_places");

        builder.Property(place => place.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(place => place.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(place => place.Name)
            .HasColumnName("name")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(place => place.Latitude)
            .HasColumnName("latitude")
            .IsRequired();

        builder.Property(place => place.Longitude)
            .HasColumnName("longitude")
            .IsRequired();

        builder.Property(place => place.CountryCode)
            .HasColumnName("country_code")
            .HasMaxLength(2);

        builder.HasIndex(place => place.UserId)
            .HasDatabaseName("ix_places_user_id");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(place => place.UserId)
            .HasConstraintName("fk_places_users")
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();
    }
}
