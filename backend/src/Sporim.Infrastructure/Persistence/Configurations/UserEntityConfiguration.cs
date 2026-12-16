using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sporim.Domain.IdentityWallet;
using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Infrastructure.Persistence.Converters;
using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence.Configurations;

internal sealed class UserEntityConfiguration : IEntityTypeConfiguration<UserEntity>
{
    public void Configure(EntityTypeBuilder<UserEntity> builder)
    {
        builder.ToTable("users", table =>
        {
            table.HasCheckConstraint(
                "chk_users_auth_contact",
                "(email IS NOT NULL) OR (auth_provider IS NOT NULL AND external_auth_id IS NOT NULL)");
            table.HasCheckConstraint(
                "chk_users_external_auth_pair",
                "(auth_provider IS NULL) = (external_auth_id IS NULL)");
        });

        builder.HasKey(u => u.Id);

        builder.Property(u => u.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(u => u.Username)
            .HasColumnName("username")
            .HasMaxLength(Username.MaxLength)
            .IsRequired();

        builder.Property(u => u.DisplayName)
            .HasColumnName("display_name")
            .HasMaxLength(DisplayName.MaxLength)
            .IsRequired();

        builder.Property(u => u.Email)
            .HasColumnName("email")
            .HasMaxLength(EmailAddress.MaxLength);

        builder.Property(u => u.AuthProvider)
            .HasColumnName("auth_provider")
            .HasMaxLength(32)
            .HasConversion(SnakeCaseEnumConverter<AuthProvider>.Instance);

        builder.Property(u => u.ExternalAuthId)
            .HasColumnName("external_auth_id")
            .HasMaxLength(ExternalAuthIdentity.MaxExternalIdLength);

        builder.Property(u => u.AvatarUrl)
            .HasColumnName("avatar_url")
            .HasMaxLength(User.MaxAvatarUrlLength);

        builder.Property(u => u.Role)
            .HasColumnName("role")
            .HasMaxLength(32)
            .HasConversion(SnakeCaseEnumConverter<UserRole>.Instance)
            .IsRequired();

        builder.Property(u => u.MarketAndResultNotificationsEnabled)
            .HasColumnName("market_and_result_notifications_enabled")
            .IsRequired();

        builder.Property(u => u.CreatedAtUtc)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(u => u.UpdatedAtUtc)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.HasIndex(u => u.Username)
            .HasDatabaseName("ux_users_username")
            .IsUnique();

        builder.HasIndex(u => u.Email)
            .HasDatabaseName("ux_users_email")
            .HasFilter("email IS NOT NULL")
            .IsUnique();

        builder.HasIndex(u => new { u.AuthProvider, u.ExternalAuthId })
            .HasDatabaseName("ux_users_external_auth")
            .HasFilter("auth_provider IS NOT NULL AND external_auth_id IS NOT NULL")
            .IsUnique();
    }
}
