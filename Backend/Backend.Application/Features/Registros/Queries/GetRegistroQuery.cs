using Backend.Application.Features.Registros.DTOs;
using MediatR;

namespace Backend.Application.Features.Registros.Queries;

public sealed record GetRegistroQuery(int Id) : IRequest<RegistroDto>;
