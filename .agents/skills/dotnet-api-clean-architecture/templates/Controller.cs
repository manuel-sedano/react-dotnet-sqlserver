// Template: Controller plano para un módulo con listado paginado.
// Reemplazar {MODULO} por el nombre real (ej. InstallationType).
// Ubicación: Api/Controllers/{MODULO}/{MODULO}Controller.cs
//
// Reglas: sin validación, sin lógica de negocio, sin try/catch.
// El middleware ResponseWrappingMiddleware envuelve la respuesta automáticamente
// (ver references/api-response-format.md). Este Controller solo retorna Ok(result).

using Application.Features.{MODULO}.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers.{MODULO};

/// <summary>
/// Expone los endpoints del módulo {MODULO}.
/// </summary>
[ApiController]
[Route("api/v1/{modulo-en-kebab-case}")]
[Authorize]
public sealed class {MODULO}Controller : ControllerBase
{
    private readonly IMediator _mediator;

    public {MODULO}Controller(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Obtiene el listado paginado de {MODULO}.
    /// </summary>
    /// <param name="query">Filtros y parámetros de paginación (Page, Limit heredados de PagedQuery).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <response code="200">Listado paginado obtenido correctamente.</response>
    /// <response code="400">Parámetros de filtro o paginación inválidos.</response>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAll(
        [FromQuery] GetAll{MODULO}Query query,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Obtiene un {MODULO} por su identificador.
    /// </summary>
    /// <response code="200">Elemento encontrado.</response>
    /// <response code="404">No existe un {MODULO} con ese Id.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetById{MODULO}Query(id), cancellationToken);
        return Ok(result);
    }
}

// Notas:
// - GetById{MODULO}Query lanza EntityNotFoundException dentro del Handler si no
//   existe; el Controller no verifica null ni retorna NotFound() manualmente.
// - No agregar [FromHeader] salvo que el contrato real del endpoint lo pida
//   explícitamente (el ejemplo de InstallationType usa querystring, no headers,
//   pese a que la descripción de parámetros dice "header param" — confirmar
//   con el equipo cuál es el binding real antes de asumir headers).
