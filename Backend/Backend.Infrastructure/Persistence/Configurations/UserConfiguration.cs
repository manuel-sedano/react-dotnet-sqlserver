using Backend.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

/// <summary>
/// Entity Framework Core configuration for the <see cref="ApplicationUser"/> entity.
/// Configures table mapping, primary key, foreign keys, constraints, and soft delete behavior.
/// </summary>
public sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    /// <summary>
    /// Configures the <see cref="ApplicationUser"/> entity.
    /// </summary>
    /// <param name="builder">The builder used to configure the entity.</param>
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        // Table and Key Configuration
        builder.ToTable("ApplicationUser");
        builder.HasKey(u => u.IdUser);

        // Primary Key
        builder.Property(u => u.IdUser)
            .IsRequired();

        // String Properties with Constraints
        builder.Property(u => u.Email)
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(u => u.FullName)
            .HasMaxLength(200)
            .IsRequired();

        // Unique Constraints
        builder.HasIndex(u => u.Email)
            .IsUnique()
            .HasDatabaseName("IX_ApplicationUsers_Email_Unique");

        // Soft Delete Configuration
        builder.Property(u => u.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        // Concurrency Control
        builder.Property(u => u.RowVersion)
            .IsRowVersion();

        // Audit Properties
        builder.Property(u => u.CreatedAt)
            .IsRequired();

        builder.Property(u => u.IdCreatedByUser)
            .IsRequired();

        builder.Property(u => u.UpdatedAt);

        builder.Property(u => u.IdUpdatedByUser);

        builder.Property(x => x.IdUser)
            .ValueGeneratedOnAdd()
            .UseIdentityColumn();


        // Self-referencing Foreign Keys for Audit Trail
        // These relations don't have a navigational back-reference as per domain design
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(u => u.IdCreatedByUser)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_ApplicationUsers_CreatedByUser");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(u => u.IdUpdatedByUser)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_ApplicationUsers_UpdatedByUser");

        // Global Filter for Soft Delete
        builder.HasQueryFilter(u => u.IsActive);
    }
}
