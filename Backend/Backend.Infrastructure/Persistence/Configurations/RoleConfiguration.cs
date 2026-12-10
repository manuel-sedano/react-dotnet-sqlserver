using Backend.Domain.Security;
using Backend.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace Backend.Infrastructure.Persistence.Configurations;
/// <summary>
/// Entity Framework Core configuration for the <see cref="Role"/> entity.
/// Configures table mapping, primary key, and role constraints.
/// </summary>
public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    /// <summary>
    /// Configures the <see cref="Role"/> entity mapping.
    /// </summary>
    /// <param name="builder">The builder used to configure the entity.</param>
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        // Table and Key Configuration
        builder.ToTable("Role");
        builder.HasKey(r => r.IdRole);
        // Primary Key

        builder.Property(st => st.IdRole)
            .ValueGeneratedOnAdd()
            .UseIdentityColumn();

        builder.Property(r => r.IdRole)
            .IsRequired();
        // Role Name as Integer (Enum)
        builder.Property(r => r.Name)
            .HasConversion<int>()
            .IsRequired();
        // Description (Required)
        builder.Property(r => r.Description)
            .HasMaxLength(500)
            .IsRequired();
        // Unique Constraint on Role Name
        builder.HasIndex(r => r.Name)
            .IsUnique()
            .HasDatabaseName("IX_Roles_Name_Unique");
        // Navigation Properties
        builder.Navigation(r => r.UserRoles)
            .HasField("userRoles");
    }
}