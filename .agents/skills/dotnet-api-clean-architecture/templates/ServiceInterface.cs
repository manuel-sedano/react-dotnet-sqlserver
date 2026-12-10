// Template: Interfaz de servicio del módulo.
// Reemplazar {MODULO} por el nombre real.
// Ubicación: Application/Interfaces/I{MODULO}Service.cs

using Application.Features.{MODULO}.DTOs;
using Application.Features.{MODULO}.Queries;
using Backend.Application.Common.Pagination;

namespace Application.Interfaces;

/// <summary>
/// Contrato de acceso a datos/lógica del módulo {MODULO}. Implementado en
/// Infrastructure/Services/{MODULO}Service.cs.
/// </summary>
public interface I{MODULO}Service
{
    /// <summary>Obtiene el listado paginado de {MODULO} aplicando los filtros de la Query.</summary>
    Task<PaginatedResponse<{MODULO}Dto>> GetAllAsync(
        GetAll{MODULO}Query query,
        CancellationToken cancellationToken);

    /// <summary>
    /// Obtiene un {MODULO} por Id. Retorna null si no existe — el Handler es
    /// responsable de lanzar EntityNotFoundException en ese caso, no el Service.
    /// </summary>
    Task<{MODULO}Dto?> GetByIdAsync(int id, CancellationToken cancellationToken);
}
