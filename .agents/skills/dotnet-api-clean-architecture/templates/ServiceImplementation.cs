// Template: Implementación del servicio con EF Core.
// Reemplazar {MODULO}, {TABLA}, y las columnas por las reales.
// Ubicación: Infrastructure/Services/{MODULO}Service.cs
//
// VERIFICAR ANTES DE COMPILAR: el constructor exacto de PaginatedResponse<T>
// no fue confirmado contra el código real (puede ser init-only o posicional).
// Este template usa inicialización por objeto; ajustar si el real difiere.

using Application.Features.{MODULO}.DTOs;
using Application.Features.{MODULO}.Queries;
using Application.Interfaces;
using Backend.Application.Common.Pagination;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services;

public sealed class {MODULO}Service : I{MODULO}Service
{
    private readonly ApplicationDbContext _dbContext;

    public {MODULO}Service(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PaginatedResponse<{MODULO}Dto>> GetAllAsync(
        GetAll{MODULO}Query query,
        CancellationToken cancellationToken)
    {
        var baseQuery = _dbContext.{TABLA}.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Name))
        {
            baseQuery = baseQuery.Where(e => e.Name.Contains(query.Name));
        }

        if (query.Estado.HasValue)
        {
            var isActive = query.Estado.Value == 1;
            baseQuery = baseQuery.Where(e => e.IsActive == isActive);
        }

        var total = await baseQuery.CountAsync(cancellationToken);

        var data = await baseQuery
            .OrderBy(e => e.Name)
            .Skip((query.Page - 1) * query.Limit)
            .Take(query.Limit)
            .Select(e => new {MODULO}Dto
            {
                Id = e.Id,
                Name = e.Name,
                Description = e.Description,
                CreatedByUser = e.CreatedByUser,
                IsActive = e.IsActive,
                CreatedAt = e.CreatedAt,
                UpdatedAt = e.UpdatedAt
            })
            .ToListAsync(cancellationToken);

        return new PaginatedResponse<{MODULO}Dto>
        {
            Data = data,
            Page = query.Page,
            Limit = query.Limit,
            Total = total
        };
    }

    public async Task<{MODULO}Dto?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return await _dbContext.{TABLA}
            .AsNoTracking()
            .Where(e => e.Id == id)
            .Select(e => new {MODULO}Dto
            {
                Id = e.Id,
                Name = e.Name,
                Description = e.Description,
                CreatedByUser = e.CreatedByUser,
                IsActive = e.IsActive,
                CreatedAt = e.CreatedAt,
                UpdatedAt = e.UpdatedAt
            })
            .FirstOrDefaultAsync(cancellationToken);
    }
}

// Nota: GetByIdAsync retorna null internamente entre capas (Service → Handler);
// esto no viola la regla "nunca retornar null como control de flujo hacia el
// cliente" — es el Handler quien traduce ese null a EntityNotFoundException
// antes de que llegue al Controller.
