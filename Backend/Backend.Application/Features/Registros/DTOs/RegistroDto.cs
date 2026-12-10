using Backend.Domain.Registros;

namespace Backend.Application.Features.Registros.DTOs;

public sealed record RegistroDto(int IdRegistro, string Nombre, string? Descripcion, DateTime FechaAlta)
{
    public static RegistroDto FromEntity(Registro entity) =>
        new(entity.IdRegistro, entity.Nombre, entity.Descripcion, entity.FechaAlta);
}
