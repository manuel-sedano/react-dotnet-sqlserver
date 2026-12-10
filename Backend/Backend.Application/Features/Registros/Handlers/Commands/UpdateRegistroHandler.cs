using Backend.Application.Features.Registros.Commands;
using Backend.Application.Common.Interfaces;
using Backend.Domain.Exceptions;
using MediatR;

namespace Backend.Application.Features.Registros.Handlers;

public sealed class UpdateRegistroHandler(IRegistroService service) : IRequestHandler<UpdateRegistroCommand, Unit>
{
    public async Task<Unit> Handle(UpdateRegistroCommand request, CancellationToken ct)
    {
        if (!await service.UpdateAsync(request.Id, request.Nombre, request.Descripcion, ct))
            throw new EntityNotFoundException("Registro", request.Id);
        return Unit.Value;
    }
}
