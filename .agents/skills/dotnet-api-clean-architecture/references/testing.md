# Testing — Convenciones

## Stack

- Framework: xUnit.
- Assertions: FluentAssertions.
- Integración: `WebApplicationFactory` (vía `CustomWebApplicationFactory`) contra
  la API real levantada en memoria.

## Estructura real de tests (por módulo)

```
tests/IntegrationTests/{NAMESPACE_BASE}.Api.IntegrationTests/
├── Endpoints/
│   └── {MODULO}ControllerTests.cs        [tests por endpoint individual]
└── Scenarios/
    └── {MODULO}CompleteScenarioTests.cs  [flujos end-to-end del módulo]
```

Si el proyecto además tiene tests unitarios de Handlers (sin levantar la API),
ubicarlos en un proyecto separado `Application.UnitTests`, replicando la misma
estructura por tipo técnico (`Features/{MODULO}/Handlers/Queries/...Tests.cs`).
No mezclar tests unitarios e de integración en el mismo proyecto/carpeta.

## Regla obligatoria por módulo nuevo

1. **`Endpoints/{MODULO}ControllerTests.cs`**: al menos un test por código de
   estado HTTP relevante (200, 400 por validación, 404 por `EntityNotFoundException`,
   409 por `BusinessRuleException` si aplica).
2. **`Scenarios/{MODULO}CompleteScenarioTests.cs`**: al menos un test que cubra
   un flujo combinado (filtros + paginación, o creación seguida de consulta).

## Qué verificar en un test de Controller paginado

- Status 200 con parámetros válidos.
- Status 400 cuando `limit` excede 100 o `page` es menor a 1 (lo valida
  `PagedQueryValidator<T>`, no hace falta re-testear la regla en cada módulo,
  pero sí confirmar que el Validator del módulo está registrado en DI).
- El envelope de respuesta contiene `meta.totalPages`, `meta.total`, `meta.page`,
  `meta.limit` (contrato de `PaginationMeta`, ver `api-response-format.md`).

## Qué NO hacer

- No testear `ResponseWrappingMiddleware` ni `GlobalExceptionHandlerMiddleware`
  en cada módulo — son infraestructura compartida ya probada; testear solo que
  el Controller del módulo produce el status/código esperado.
- No usar `Thread.Sleep` para esperar operaciones asíncronas.
- No dejar `[Fact(Skip = "...")]` sin ticket asociado.
