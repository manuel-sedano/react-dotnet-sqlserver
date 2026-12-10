namespace Backend.Application.Common.Interfaces;

/// <summary>
/// Resultado del chequeo de salud de la API.
/// </summary>
public class HealthCheckResult
{
    /// <summary>
    /// Estado general: "ok", "degraded", "error".
    /// </summary>
    public string Status { get; set; } = "ok";

    /// <summary>
    /// Estado de la base de datos: "ok", "error".
    /// </summary>
    public string Database { get; set; } = "ok";

    /// <summary>
    /// Timestamp UTC del chequeo.
    /// </summary>
    public DateTime Timestamp { get; set; }

    /// <summary>
    /// Ambiente de ejecución: Development, Staging, Production.
    /// </summary>
    public string Environment { get; set; } = string.Empty;

    /// <summary>
    /// Mensaje de error detallado (solo en desarrollo).
    /// </summary>
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Interfaz para orquestar el chequeo de salud general de la API.
/// Coordina múltiples servicios de salud (BD, cache, etc).
/// </summary>
public interface IHealthCheckService
{
    /// <summary>
    /// Realiza un chequeo de salud completo de la API.
    /// </summary>
    /// <returns>Resultado del chequeo de salud con estado y detalles.</returns>
    Task<HealthCheckResult> CheckHealthAsync();
}
