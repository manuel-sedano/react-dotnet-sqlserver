# Manejo de Errores — Excepciones de Dominio

## Regla central

**Ni el Controller ni el Handler usan `try/catch`.** Toda situación de error se
comunica lanzando una excepción de dominio. `GlobalExceptionHandlerMiddleware`
(en `Backend.Api.Middleware`) la captura y la traduce a `ProblemDetails`.

## Jerarquía real

```
Exception
└── DomainException(string message, int errorCode = 0)
    ├── DomainException(string message, int errorCode, Exception innerException)
    ├── BusinessRuleException(string message, int errorCode = 0, string? fieldName = null)
    └── EntityNotFoundException(string entityName, object? entityId = null, int errorCode = 0)

FluentValidation.ValidationException   (no hereda de DomainException — es de la librería FluentValidation)
```

**No existe `NotFoundException`.** El equivalente real es `EntityNotFoundException`.
No usar `try/catch` con `throw new NotFoundException(...)`: esa clase no existe en
este proyecto.

## Mapeo excepción → status HTTP → ProblemDetails

| Excepción | Status | Tipo de ProblemDetails |
|---|---|---|
| `FluentValidation.ValidationException` | 400 | Validation |
| `EntityNotFoundException` | 404 | NotFound |
| `BusinessRuleException` | 409 | Conflict |
| `DomainException` (genérica, no las anteriores) | 422 | UnprocessableEntity |
| `UnauthorizedAccessException` | 403 | Forbidden |
| `ArgumentException` | 400 | Validation |
| Cualquier otra | 500 | ServerError |

## Cuándo usar cada una

- **`EntityNotFoundException("InstallationType", id)`** — el recurso solicitado por
  Id/clave no existe. Se usa en Queries de detalle (`GetById...`) y en Commands
  que operan sobre un recurso existente (`Update`, `Delete`).
- **`BusinessRuleException("mensaje", fieldName: "campo")`** — una regla de negocio
  impide la operación aunque el input tenga formato válido (ej. "no se puede
  desactivar un tipo de instalación en uso").
- **`DomainException`** — error de dominio genérico que no encaja en los dos
  anteriores. Usar con moderación; preferir las subclases específicas.
- **`FluentValidation.ValidationException`** — nunca se lanza manualmente en el
  Handler; la lanza `ValidationBehavior` automáticamente cuando un `IValidator`
  falla. El Handler no necesita (ni debe) volver a validar formato/rango.

## Ejemplo correcto en un Handler

```csharp
public async Task<InstallationTypeDto> Handle(GetInstallationTypeByIdQuery request, CancellationToken ct)
{
    var result = await _installationTypeService.GetByIdAsync(request.Id, ct);

    if (result is null)
        throw new EntityNotFoundException(nameof(InstallationType), request.Id);

    return result;
}
```

No envolver esto en `try/catch`: si `_installationTypeService` lanza cualquier otra
excepción no controlada, debe propagarse tal cual hasta el middleware global.
