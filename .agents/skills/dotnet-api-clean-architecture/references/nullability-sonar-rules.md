# Nullability Estricta y Reglas de SonarQube

Estas reglas son no negociables y aplican a todo archivo `.cs` generado o
modificado en este proyecto.

## Nullability (Nullable Reference Types habilitado)

1. El código debe compilar **sin warnings de nullability** (rango CS8597–CS8847).
2. Nunca usar `#nullable disable` en archivos nuevos.
3. Propiedades, parámetros y retornos son **no nullable por defecto**.
4. Usar `?` solo cuando el dominio o el contrato lo exige explícitamente
   (ej. un filtro opcional de Query: `string? Name`).
5. **DTOs de respuesta siempre completamente inicializados:**
   - `string` → `string.Empty` (nunca `null`).
   - Colecciones → `new()` (nunca `null`, nunca dejar sin inicializar).
   - Objetos anidados → `new()` con sus propios defaults.
   - Solo campos de error u opcionales genuinos pueden ser `null`.
6. Nunca retornar `null` como mecanismo de control de flujo (usar excepción,
   ver `error-handling.md`).
7. Nunca usar el operador null-forgiving (`!`) para silenciar warnings.
   Única excepción real: inicialización framework-driven (ej. `DbSet<T>` de EF Core).
8. Firmas de Handlers, Services e Interfaces deben ser consistentes en nullability
   entre sí (si el Service retorna `Task<Dto?>`, la interfaz también lo declara así).
9. Todo parámetro nullable se valida con FluentValidation (`When(...)` /
   `.HasValue`) antes de usarse condicionalmente en una consulta — nunca
   dereferenciarlo directo.
10. Los `switch` expressions deben ser exhaustivos (usar `_` o un caso `null`
    explícito).

## Ejemplo de DTO correctamente inicializado

```csharp
public sealed class InstallationTypeDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string CreatedByUser { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }   // opcional real: puede no existir aún
}
```

## Límite de parámetros (SonarQube)

**Máximo 6 parámetros** por método o constructor. Si un método necesita más datos:
- Encapsular en un DTO o Value Object.
- Nunca desarmar un DTO en el Controller para pasar sus campos como parámetros
  individuales al Handler/Service — pasar el DTO/Command completo.

## Otras reglas Sonar a respetar sin excepción

- 0 bugs, 0 code smells críticos/bloqueantes.
- No duplicar lógica ya cubierta por un validador o comportamiento genérico
  (paginación, ids) — reutilizar `PagedQueryValidator<T>` en vez de reescribir
  las mismas reglas de `Page`/`Limit` en cada validador específico.
- Complejidad cognitiva de un método: si el Handler necesita más de una rama de
  decisión no trivial, extraer a un método privado con nombre descriptivo en vez
  de anidar condicionales.
- Evitar instanciar (`new`) tipos de infraestructura o entidades directamente
  dentro del Controller — el Controller solo construye el Command/Query (un
  record simple) y lo envía vía `_mediator.Send()`. Esto no contradice la regla
  de DTOs inicializados con `new()`: esa inicialización ocurre dentro del DTO/
  Service/Handler, no como lógica de negocio en el Controller.
