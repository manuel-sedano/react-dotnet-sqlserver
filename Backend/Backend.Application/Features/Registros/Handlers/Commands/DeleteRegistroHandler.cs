using Backend.Application.Features.Registros.Commands;
using Backend.Application.Common.Interfaces;
using Backend.Domain.Exceptions;
using MediatR;

namespace Backend.Application.Features.Registros.Handlers;

public sealed class DeleteRegistroHandler(IRegistroService service) : IRequestHandler<DeleteRegistroCommand, Unit>
{
    public async Task<Unit> Handle(DeleteRegistroCommand request, CancellationToken ct)
    {
        if (!await service.DeleteAsync(request.Id, ct))
            throw new EntityNotFoundException("Registro", request.Id);
        return Unit.Value;
    }
}
