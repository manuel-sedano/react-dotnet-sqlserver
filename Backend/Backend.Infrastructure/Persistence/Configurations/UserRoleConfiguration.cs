using Backend.Domain.Security;
using Backend.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace Backend.Infrastructure.Persistence.Configurations;
/// <summary>
/// Entity Framework Core configuration for the <see cref="UserRole"/> entity.
/// Configures table mapping, composite primary key, foreign keys, and many-to-many relationship constraints.
/// </summary>
public sealed class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    /// <summary>
    /// Configures the <see cref="UserRole"/> entity mapping.
    /// </summary>
    /// <param name="builder">The builder used to configure the entity.</param>
    public void Configure(EntityTypeBuilder<UserRole> builder)
    {
        // Table and Composite Key Configuration
        builder.ToTable("UserRole");

        builder.HasKey(ur => new { ur.IdUser, ur.IdRole });
        // Primary Key Components
        builder.Property(ur => ur.IdUser)
            .IsRequired();
        builder.Property(ur => ur.IdRole)
            .IsRequired();
        // Timestamp
        builder.Property(ur => ur.AssignedAt)
            .IsRequired()
            .HasColumnType("datetime2")
            .HasDefaultValueSql("GETUTCDATE()");
        // Foreign Key: User
        builder.HasOne(ur => ur.User)
            .WithMany(u => u.UserRoles)
            .HasForeignKey(ur => ur.IdUser)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_UserRoles_User");
        // Foreign Key: Role
        builder.HasOne(ur => ur.Role)
            .WithMany(r => r.UserRoles)
            .HasForeignKey(ur => ur.IdRole)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_UserRoles_Role");
        // Indexes for efficient queries
        builder.HasIndex(ur => ur.IdUser)
            .HasDatabaseName("IX_UserRoles_User");
        builder.HasIndex(ur => ur.IdRole)
            .HasDatabaseName("IX_UserRoles_Role");
        builder.HasIndex(ur => ur.AssignedAt)
            .HasDatabaseName("IX_UserRoles_AssignedAt");
    }
}
