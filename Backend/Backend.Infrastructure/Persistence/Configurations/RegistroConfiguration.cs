using Backend.Domain.Registros;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

/// <summary>Mapeo EF Core de <see cref="Registro"/> a la tabla <c>dbo.Registro</c>.</summary>
public sealed class RegistroConfiguration : IEntityTypeConfiguration<Registro>
{
    public void Configure(EntityTypeBuilder<Registro> builder)
    {
        builder.ToTable("Registro", "dbo");
        builder.HasKey(r => r.IdRegistro);

        builder.Property(r => r.IdRegistro).ValueGeneratedOnAdd();
        builder.Property(r => r.Nombre).HasMaxLength(200).IsRequired();
        builder.Property(r => r.Descripcion).HasMaxLength(1000);
        builder.Property(r => r.FechaAlta).IsRequired();
        builder.Property(r => r.UsuarioAlta).HasMaxLength(256).IsRequired();
        builder.Property(r => r.RowVersion).IsRowVersion();
    }
}
