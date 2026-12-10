// Template: Handler de Query paginada. Delega en I{MODULO}Service, sin try/catch,
// sin construir el envelope de respuesta manualmente.
// Reemplazar {MODULO} por el nombre real.
// Ubicación: Application/Features/{MODULO}/Handlers/Queries/GetAll{MODULO}Handler.cs

using Application.Features.{MODULO}.DTOs;
using Application.Features.{MODULO}.Queries;
using Application.Interfaces;
using Backend.Application.Common.Pagination;
using MediatR;

namespace Application.Features.{MODULO}.Handlers.Queries;

public sealed class GetAll{MODULO}Handler
    : IRequestHandler<GetAll{MODULO}Query, PaginatedResponse<{MODULO}Dto>>
{
    private readonly I{MODULO}Service _service;

    public GetAll{MODULO}Handler(I{MODULO}Service service)
    {
        _service = service;
    }

    public Task<PaginatedResponse<{MODULO}Dto>> Handle(
        GetAll{MODULO}Query request,
        CancellationToken cancellationToken)
    {
        // El Handler delega toda la consulta al Service; no accede a EF Core
        // directamente ni contiene lógica de negocio.
        return _service.GetAllAsync(request, cancellationToken);
    }
}

// Nota: no se usa try/catch. Si el Service falla, la excepción se propaga y
// GlobalExceptionHandlerMiddleware la traduce a ProblemDetails
// (ver references/error-handling.md).
