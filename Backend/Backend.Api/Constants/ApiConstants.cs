namespace Backend.Api.Constants;

/// <summary>
/// Constantes compartidas de la capa API.
/// Centraliza nombres de headers HTTP y claves de HttpContext.Items
/// para evitar magic strings duplicados entre middlewares y filtros.
/// </summary>
public static class ApiConstants
{
    /// <summary>
    /// Nombres de headers HTTP enviados y recibidos por la API.
    /// Alineados con los lineamientos de APIs de YPF.
    /// </summary>
    public static class Headers
    {
        /// <summary>
        /// Header de correlación para trazabilidad de solicitudes.
        /// Lineamiento YPF: <c>CorrelationId: [GUID]</c> (sin prefijo X-).
        /// </summary>
        public const string CorrelationId = "CorrelationId";

        /// <summary>
        /// Header de identificación de la aplicación origen.
        /// Lineamiento YPF: <c>ApplicationId: [Nombre]</c>.
        /// </summary>
        public const string ApplicationId = "ApplicationId";
    }

    /// <summary>
    /// Claves utilizadas en <see cref="Microsoft.AspNetCore.Http.HttpContext.Items"/>
    /// para propagar datos a través del pipeline de middlewares.
    /// </summary>
    public static class ContextItems
    {
        /// <summary>
        /// Clave donde <see cref="Backend.Api.Middleware.CorrelationIdMiddleware"/>
        /// almacena el valor del CorrelationId para consumo en middlewares posteriores.
        /// </summary>
        public const string CorrelationId = "CorrelationId";
    }
}
