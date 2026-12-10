using Backend.Application.Common.Interfaces;
using Backend.Application.Common.Pagination;
using Backend.Application.Features.Registros.DTOs;
using Backend.Application.Features.Registros.Queries;
using MediatR;

namespace Backend.Application.Features.Registros.Handlers;

public sealed class ListRegistrosHandler(IRegistroService service)
    : IRequestHandler<ListRegistrosQuery, PaginatedResponse<RegistroDto>>
{
    public Task<PaginatedResponse<RegistroDto>> Handle(ListRegistrosQuery request, CancellationToken ct) =>
        service.ListAsync(request.Page, request.Limit, ct);
}
