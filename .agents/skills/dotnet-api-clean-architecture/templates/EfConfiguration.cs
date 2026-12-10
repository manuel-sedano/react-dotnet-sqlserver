// Template: Configuración de EF Core para la entidad del módulo.
// Reemplazar {MODULO}, {SCHEMA}, {TABLA_DB} por los reales.
// Ubicación: Infrastructure/Persistence/Configurations/{MODULO}Configuration.cs

using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public sealed class {MODULO}Configuration : IEntityTypeConfiguration<{MODULO}>
{
    public void Configure(EntityTypeBuilder<{MODULO}> builder)
    {
        builder.ToTable("{TABLA_DB}", schema: "{SCHEMA}");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Name)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(e => e.Description)
            .HasMaxLength(500);

        builder.Property(e => e.CreatedByUser)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(e => e.IsActive)
            .IsRequired();

        builder.Property(e => e.CreatedAt)
            .IsRequired();

        builder.Property(e => e.UpdatedAt);
    }
}

// Ejemplo real de este módulo: db_gdi.InstallationType
// -> builder.ToTable("InstallationType", schema: "db_gdi");
