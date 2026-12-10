using Backend.Application.Features.Registros.Commands;
using Backend.Application.Common.Interfaces;
using Backend.Application.Common.Interfaces.Security;
using Backend.Application.Features.Registros.DTOs;
using MediatR;

namespace Backend.Application.Features.Registros.Handlers;

public sealed class CreateRegistroHandler(IRegistroService service, ICurrentUserService currentUser)
    : IRequestHandler<CreateRegistroCommand, RegistroDto>
{
    public async Task<RegistroDto> Handle(CreateRegistroCommand request, CancellationToken ct)
    {
        var subject = currentUser.GetClaimValue("sub");
        if (string.IsNullOrWhiteSpace(subject) || subject.Length > 256)
            throw new UnauthorizedAccessException("Identidad de usuario inválida.");
        return await service.CreateAsync(request.Nombre, request.Descripcion, subject, ct);
    }
}
