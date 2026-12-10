using Backend.Application.Features.Registros.DTOs;
using MediatR;

namespace Backend.Application.Features.Registros.Commands;

public sealed record CreateRegistroCommand(string Nombre, string? Descripcion) : IRequest<RegistroDto>;
