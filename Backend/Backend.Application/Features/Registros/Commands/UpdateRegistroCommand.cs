using MediatR;

namespace Backend.Application.Features.Registros.Commands;

public sealed record UpdateRegistroCommand(int Id, string Nombre, string? Descripcion) : IRequest<Unit>;
