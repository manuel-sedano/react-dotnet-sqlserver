using Asp.Versioning;
using Backend.Api.Constants;
using Backend.Application.Features.Registros.Commands;
using Backend.Application.Features.Registros.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

/// <summary>Ejemplo reutilizable de CQRS, validación, paginación y autorización.</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/registros")]
public sealed class RegistrosController(ISender mediator) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.ReadOrWrite)]
    public async Task<IActionResult> List([FromQuery] ListRegistrosQuery query, CancellationToken ct) =>
        Ok(await mediator.Send(query, ct));

    [HttpGet("{id:int}")]
    [Authorize(Policy = AuthorizationPolicies.ReadOrWrite)]
    public async Task<IActionResult> Get(int id, CancellationToken ct) =>
        Ok(await mediator.Send(new GetRegistroQuery(id), ct));

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.Write)]
    public async Task<IActionResult> Create([FromBody] RegistroRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new CreateRegistroCommand(request.Nombre ?? string.Empty, request.Descripcion), ct);
        return CreatedAtAction(nameof(Get), new { version = "1", id = result.IdRegistro }, result);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = AuthorizationPolicies.Write)]
    public async Task<IActionResult> Update(int id, [FromBody] RegistroRequest request, CancellationToken ct)
    {
        await mediator.Send(new UpdateRegistroCommand(id, request.Nombre ?? string.Empty, request.Descripcion), ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = AuthorizationPolicies.Write)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await mediator.Send(new DeleteRegistroCommand(id), ct);
        return NoContent();
    }
}

// MVC handles malformed JSON; business validation belongs to MediatR validators.
public sealed record RegistroRequest(string? Nombre, string? Descripcion);
