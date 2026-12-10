using MediatR;

namespace Backend.Application.Features.Registros.Commands;

public sealed record DeleteRegistroCommand(int Id) : IRequest<Unit>;
