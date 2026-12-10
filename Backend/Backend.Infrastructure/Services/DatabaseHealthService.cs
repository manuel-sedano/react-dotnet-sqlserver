using Backend.Application.Common.Interfaces;
using Backend.Infrastructure.Persistence;
using Microsoft.Extensions.Logging;

namespace Backend.Infrastructure.Services;

/// <summary>
/// Implementación del servicio de verificación de salud de base de datos.
/// Encapsula la lógica de conectividad y manejo de errores.
/// </summary>
public sealed class DatabaseHealthService : IDatabaseHealthService
{
    private readonly AppDbContext _dbContext;
    private readonly ILogger<DatabaseHealthService> _logger;

    public DatabaseHealthService(
        AppDbContext dbContext,
        ILogger<DatabaseHealthService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    /// <summary>
    /// Verifica la conectividad a la base de datos.
    /// </summary>
    /// <returns>
    /// Tupla (IsHealthy, ErrorMessage):
    /// - IsHealthy: true si la BD es accesible, false en caso contrario.
    /// - ErrorMessage: null si es healthy, mensaje descriptivo si hay error.
    /// </returns>
    public async Task<(bool IsHealthy, string? ErrorMessage)> CheckDatabaseHealthAsync()
    {
        try
        {
            var canConnect = await _dbContext.Database.CanConnectAsync();

            if (!canConnect)
            {
                _logger.LogWarning("La base de datos no está accesible");
                return (false, "Database connection timed out or server unreachable");
            }

            _logger.LogInformation("Verificación de salud de BD exitosa");
            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al verificar la conectividad de la base de datos");
            return (false, ex.Message);
        }
    }
}
