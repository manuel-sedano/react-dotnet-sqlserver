// Template: Query paginada — hereda PagedQuery<T>, NO redeclara Page/Limit.
// Reemplazar {MODULO} y las propiedades de filtro por las reales.
// Ubicación: Application/Features/{MODULO}/Queries/GetAll{MODULO}Query.cs

using Application.Features.{MODULO}.DTOs;
using Backend.Application.Common.Pagination;

namespace Application.Features.{MODULO}.Queries;

/// <summary>
/// Query para obtener el listado paginado de {MODULO}, con filtros opcionales.
/// Page y Limit se heredan de PagedQuery{T} — no redeclarar aquí.
/// </summary>
public sealed class GetAll{MODULO}Query : PagedQuery<PaginatedResponse<{MODULO}Dto>>
{
    /// <summary>Filtro opcional por nombre (búsqueda parcial).</summary>
    public string? Name { get; init; }

    /// <summary>Filtro opcional por estado (activo/inactivo).</summary>
    public int? Estado { get; init; }
}
