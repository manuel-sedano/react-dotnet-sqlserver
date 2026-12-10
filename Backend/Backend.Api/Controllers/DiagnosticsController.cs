using Backend.Api.Constants;
using Backend.Application.Common.Interfaces;
using Backend.Application.Common.Interfaces.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

/// <summary>
/// Endpoints de diagnóstico para verificar conectividad y claims del usuario autenticado.
/// </summary>
[ApiController]
[Route("diagnostics")]
public sealed class DiagnosticsController : ControllerBase
{
    private readonly ICurrentUserService _currentUser;
    private readonly IHealthCheckService _healthCheckService;
    private readonly IWebHostEnvironment _environment;

    public DiagnosticsController(
        ICurrentUserService currentUser,
        IHealthCheckService healthCheckService,
        IWebHostEnvironment environment)
    {
        _currentUser = currentUser;
        _healthCheckService = healthCheckService;
        _environment = environment;
    }

    /// <summary>
    /// Verifica que la API está operativa. No requiere autenticación.
    /// </summary>
    /// <returns>Estado de la API con timestamp y ambiente.</returns>
    /// <response code="200">La API está operativa.</response>
    /// <response code="503">La API está degradada o con errores.</response>
    [HttpGet("ping")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Ping()
    {
        var healthCheck = await _healthCheckService.CheckHealthAsync();
        
        // El Controller enriquece el resultado con información del ambiente y maneja seguridad
        healthCheck.Environment = _environment.EnvironmentName;
        
        // Ocultar detalles de error en producción
        if (!_environment.IsProduction() || healthCheck.Status == "ok")
        {
            // En desarrollo o si todo está ok, mantener el mensaje original
        }
        else
        {
            // En producción con errores, ocultar detalles sensibles
            if (healthCheck.Status == "degraded")
                healthCheck.ErrorMessage = "Database connection failed";
            else if (healthCheck.Status != "ok")
                healthCheck.ErrorMessage = "Health check failed";
        }

        if (healthCheck.Status != "ok")
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, healthCheck);
        }

        return Ok(healthCheck);
    }

    /// <summary>
    /// Retorna los claims del usuario autenticado. Requiere rol api.read o api.write.
    /// </summary>
    /// <returns>Información del usuario autenticado incluyendo roles y claims.</returns>
    /// <response code="200">Claims del usuario autenticado.</response>
    /// <response code="401">Token JWT ausente o inválido.</response>
    /// <response code="403">Token válido pero sin los roles requeridos.</response>
    [HttpGet("whoami")]
    [Authorize(Policy = AuthorizationPolicies.ReadOrWrite)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public IActionResult WhoAmI()
    {
        var claims = HttpContext.User.Claims
            .Select(c => new { type = c.Type, value = c.Value })
            .ToList();

        return Ok(new
        {
            name            = _currentUser.Name,
            email           = _currentUser.Email,
            isAuthenticated = _currentUser.IsAuthenticated,
            roles           = _currentUser.Roles,
            claims
        });
    }
}
