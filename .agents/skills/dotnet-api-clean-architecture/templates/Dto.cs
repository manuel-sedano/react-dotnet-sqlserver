// Template: DTO de respuesta — completamente inicializado, sin nulls innecesarios.
// Reemplazar {MODULO} y propiedades por las reales.
// Ubicación: Application/Features/{MODULO}/DTOs/{MODULO}Dto.cs
//
// IMPORTANTE: este DTO NUNCA incluye success/data/meta. Ese formato lo arma
// ResponseWrappingMiddleware (ver references/api-response-format.md).

namespace Application.Features.{MODULO}.DTOs;

/// <summary>
/// Representa un {MODULO} en las respuestas de la API.
/// </summary>
public sealed class {MODULO}Dto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string CreatedByUser { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }

    /// <summary>Opcional real: puede no existir si el registro nunca fue actualizado.</summary>
    public DateTime? UpdatedAt { get; init; }
}
