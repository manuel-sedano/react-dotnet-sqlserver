using Backend.Application.Common.Pagination;
using Backend.Application.Features.Registros.DTOs;

namespace Backend.Application.Common.Interfaces;

public interface IRegistroService
{
    Task<PaginatedResponse<RegistroDto>> ListAsync(int page, int limit, CancellationToken ct);
    Task<RegistroDto?> GetAsync(int id, CancellationToken ct);
    Task<RegistroDto> CreateAsync(string nombre, string? descripcion, string usuarioAlta, CancellationToken ct);
    Task<bool> UpdateAsync(int id, string nombre, string? descripcion, CancellationToken ct);
    Task<bool> DeleteAsync(int id, CancellationToken ct);
}
