using Backend.Application.Common.Interfaces;
using Backend.Application.Common.Pagination;
using Backend.Application.Features.Registros.DTOs;
using Microsoft.Data.SqlClient;
using System.Data;
using Backend.Domain.Registros;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Services;

/// <summary>Ejemplo de acceso a SQL Server mediante EF Core y procedimientos almacenados YPF.</summary>
public sealed class RegistroService(AppDbContext db) : IRegistroService
{
    public async Task<PaginatedResponse<RegistroDto>> ListAsync(int page, int limit, CancellationToken ct)
    {
        // Materialize the stored procedure before mapping; EF cannot compose over EXEC.
        var total = new SqlParameter("@Total", SqlDbType.Int) { Direction = ParameterDirection.Output };
        var rows = await db.Registros.FromSqlRaw(
            "EXEC dbo.Registro_List @Page, @Limit, @Total OUTPUT",
            new SqlParameter("@Page", page), new SqlParameter("@Limit", limit), total)
            .AsNoTracking().ToListAsync(ct);
        return new PaginatedResponse<RegistroDto>
        {
            Data = rows.Select(RegistroDto.FromEntity).ToArray(),
            Page = page,
            Limit = limit,
            Total = Convert.ToInt32(total.Value)
        };
    }

    public async Task<RegistroDto?> GetAsync(int id, CancellationToken ct)
    {
        var row = (await db.Registros.FromSqlInterpolated($"EXEC dbo.Registro_Select @IdRegistro = {id}")
            .AsNoTracking().ToListAsync(ct)).SingleOrDefault();
        return row is null ? null : RegistroDto.FromEntity(row);
    }

    public async Task<RegistroDto> CreateAsync(string nombre, string? descripcion, string usuarioAlta, CancellationToken ct)
    {
        var registro = Registro.Create(nombre, descripcion, usuarioAlta);
        return RegistroDto.FromEntity((await db.Registros.FromSqlInterpolated($"EXEC dbo.Registro_Insert @Nombre = {registro.Nombre}, @Descripcion = {registro.Descripcion}, @UsuarioAlta = {registro.UsuarioAlta}")
            .AsNoTracking().ToListAsync(ct)).Single());
    }

    public async Task<bool> UpdateAsync(int id, string nombre, string? descripcion, CancellationToken ct) =>
        (await db.Registros.FromSqlInterpolated($"EXEC dbo.Registro_Update @IdRegistro = {id}, @Nombre = {nombre.Trim()}, @Descripcion = {descripcion?.Trim()}")
            .AsNoTracking().ToListAsync(ct)).Count == 1;

    public async Task<bool> DeleteAsync(int id, CancellationToken ct) =>
        (await db.Registros.FromSqlInterpolated($"EXEC dbo.Registro_Delete @IdRegistro = {id}")
            .AsNoTracking().ToListAsync(ct)).Count == 1;
}
