using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TravelEngine.Infrastructure.Identity;

namespace TravelEngine.Infrastructure.Persistence.Configurations;

internal sealed class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        builder.ToTable("user_sessions", table =>
        {
            table.HasCheckConstraint(
                "ck_user_sessions_expiration",
                "expires_at_utc > created_at_utc");

            table.HasCheckConstraint(
                "ck_user_sessions_revocation",
                "revoked_at_utc >= created_at_utc");
        });

        builder.HasKey(session => session.Id)
            .HasName("pk_user_sessions");

        builder.Property(session => session.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(session => session.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(session => session.CreatedAtUtc)
            .HasColumnName("created_at_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(session => session.ExpiresAtUtc)
            .HasColumnName("expires_at_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(session => session.RevokedAtUtc)
            .HasColumnName("revoked_at_utc")
            .HasColumnType("timestamp with time zone");

        builder.HasIndex(session => session.UserId)
            .HasDatabaseName("ix_user_sessions_user_id");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(session => session.UserId)
            .HasConstraintName("fk_user_sessions_users")
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();
    }
}
