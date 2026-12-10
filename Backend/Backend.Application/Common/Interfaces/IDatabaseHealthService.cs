namespace Backend.Application.Common.Interfaces;

/// <summary>
/// Interfaz para verificar la salud de la conexión a base de datos.
/// Abstrae la lógica de conectividad de BD de la orquestación general.
/// </summary>
public interface IDatabaseHealthService
{
    /// <summary>
    /// Verifica si la base de datos es accesible.
    /// </summary>
    /// <returns>Tupla con (isHealthy, errorMessage)</returns>
    Task<(bool IsHealthy, string? ErrorMessage)> CheckDatabaseHealthAsync();
}
