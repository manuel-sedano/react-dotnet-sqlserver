using Backend.Application.Common.Interfaces;
using Backend.Application.Features.Registros.DTOs;
using Backend.Application.Features.Registros.Queries;
using Backend.Domain.Exceptions;
using MediatR;

namespace Backend.Application.Features.Registros.Handlers;

public sealed class GetRegistroHandler(IRegistroService service) : IRequestHandler<GetRegistroQuery, RegistroDto>
{
    public async Task<RegistroDto> Handle(GetRegistroQuery request, CancellationToken ct) =>
        await service.GetAsync(request.Id, ct)
            ?? throw new EntityNotFoundException("Registro", request.Id);
}
