using Backend.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;

namespace Backend.Application.Services;

/// <summary>
/// Implementación del servicio de chequeo de salud general de la API.
/// Orquesta los chequeos parciales y construye el resultado final.
/// Nota: Environment se asigna en el Controller (separación de responsabilidades).
/// </summary>
public sealed class HealthCheckService : IHealthCheckService
{
    private readonly IDatabaseHealthService _databaseHealthService;
    private readonly ILogger<HealthCheckService> _logger;

    public HealthCheckService(
        IDatabaseHealthService databaseHealthService,
        ILogger<HealthCheckService> logger)
    {
        _databaseHealthService = databaseHealthService;
        _logger = logger;
    }

    /// <summary>
    /// Realiza un chequeo de salud completo de la API.
    /// Coordina el chequeo de BD y construye el resultado general.
    /// </summary>
    /// <returns>Resultado del chequeo de salud con estado y detalles.</returns>
    public async Task<HealthCheckResult> CheckHealthAsync()
    {
        var result = new HealthCheckResult
        {
            Timestamp = DateTime.UtcNow
        };

        try
        {
            // Chequear salud de la base de datos
            var (databaseHealthy, dbErrorMessage) = await _databaseHealthService.CheckDatabaseHealthAsync();

            if (!databaseHealthy)
            {
                _logger.LogWarning("Health check degradado: base de datos no disponible");
                result.Database = "error";
                result.Status = "degraded";
                result.ErrorMessage = dbErrorMessage;
                return result;
            }

            // Todos los chequeos pasaron
            result.Database = "ok";
            result.Status = "ok";
            _logger.LogInformation("Health check exitoso");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado durante health check");
            result.Database = "error";
            result.Status = "error";
            result.ErrorMessage = ex.Message;
        }

        return result;
    }
}

