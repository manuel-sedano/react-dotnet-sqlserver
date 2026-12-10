---
name: dotnet-api-clean-architecture
description: Lineamientos obligatorios para generar, revisar o modificar código de APIs en .NET (Controllers + Clean Architecture + MediatR + FluentValidation). Usar esta skill siempre que se escriba código .NET, se cree un endpoint, un Controller, un caso de uso (Command/Query), una entidad, un validador, un servicio, o cualquier archivo dentro de un proyecto backend .NET, incluso si el usuario no lo pide explícitamente. Cubre reutilización obligatoria de infraestructura común (paginación, behaviors, middleware, excepciones, response wrapping), convenciones de nombres, estructura de carpetas por tipo técnico, reglas de nullability y reglas de SonarQube (máximo de parámetros, code smells).
---

# .NET API - Clean Architecture (Controllers + MediatR)

## Overview

Esta skill define el estándar único para construir endpoints en este proyecto backend .NET.
El objetivo es que el agente NUNCA reinvente infraestructura que ya existe (paginación,
manejo de errores, formato de respuesta, logging) y que todo código nuevo sea consistente
con los módulos ya desarrollados.

- Estilo de endpoint: **Controllers** (`[ApiController]`), no Minimal APIs.
- Patrón de casos de uso: **CQRS con MediatR** (Commands + Queries).
- Validación: **FluentValidation** vía `ValidationBehavior` global (nunca en el Controller).
- Errores: **excepciones de dominio**, nunca `try/catch` en Controller ni Handler.
  El `GlobalExceptionHandlerMiddleware` traduce la excepción a `ProblemDetails`.
- Formato de salida: **`ResponseWrappingMiddleware`** envuelve automáticamente la
  respuesta del Handler en `{ data, meta, errors }`. El Handler y el Controller
  NUNCA construyen ese sobre manualmente.
- Estructura de carpetas: **por tipo técnico** (`Queries/`, `Handlers/`, `DTOs/`,
  `Validators/`), no por caso de uso individual.

## Componentes globales existentes — PROHIBIDO recrearlos

Antes de generar código, asumir que estos componentes YA EXISTEN en el proyecto.
Nunca generar clases equivalentes, ni versiones específicas por módulo:

| Componente | Ubicación | Detalle |
|---|---|---|
| `IPagedRequest` | `Backend.Application.Common.Interfaces` | `int Page`, `int Limit` |
| `PagedQuery<TResponse>` | `Backend.Application.Common.Pagination` | `abstract class`, implementa `IRequest<TResponse>` e `IPagedRequest`. `Page` default 1, `Limit` default 10. |
| `PagedQueryValidator<T>` | `Backend.Application.Common.Pagination` | `abstract class`, valida `Page >= 1` y `1 <= Limit <= 100`. |
| `PaginatedResponse<T>` | `Backend.Application.Common.Pagination` | `sealed class` con `Data`, `Page`, `Limit`, `Total`, `TotalPages`. |
| `ValidationBehavior<TRequest,TResponse>` | `Backend.Application.Common.Behaviors` | Ejecuta todos los `IValidator<TRequest>` registrados; lanza `FluentValidation.ValidationException` si hay fallas. |
| `LoggingBehavior<TRequest,TResponse>` | `Backend.Application.Common.Behaviors` | Loguea inicio/fin/duración/usuario de cada Command/Query vía `ICurrentUserService?`. |
| `GlobalExceptionHandlerMiddleware` | `Backend.Api.Middleware` | Traduce excepciones a `ProblemDetails` (ver `references/error-handling.md`). |
| `ResponseWrappingMiddleware` | `Backend.Api.Middleware` | Envuelve toda respuesta exitosa en `ApiResponse<T>` (ver `references/api-response-format.md`). |
| `DomainException`, `EntityNotFoundException`, `BusinessRuleException` | `Backend.Domain.Exceptions` | Ver `references/error-handling.md`. **No existe `NotFoundException`: el equivalente real es `EntityNotFoundException`.** |
| `ApiResponse<T>`, `IApiMeta`, `CountMeta`, `PaginationMeta`, `OperationMeta` | `Backend.Application.Common.Responses` | Metadata de la respuesta envuelta. Nunca se instancian manualmente en Handler/Controller. |

**Verificado en este template:** `IPagedRequest` existe en `Common/Interfaces/` y `PaginatedResponse<T>` utiliza propiedades `init`. El módulo `Features/Registros/` es el ejemplo real; usa la inicialización por objeto y comprueba el código actual antes de extenderlo.

## When to Apply

Consultar esta skill cuando:
- Se cree, modifique o revise cualquier archivo `.cs` dentro del backend.
- Se agregue un nuevo módulo, Controller, Command, Query, Handler, Service, DTO o Validator.
- Se implemente un endpoint paginado o no paginado.
- Se maneje autenticación, autorización, logging o errores.
- Se escriban tests unitarios o de integración.
- El usuario mencione: "endpoint", "módulo", "controller", "query", "paginado",
  "servicio", "DTO", aunque no cite esta skill por nombre.

## Instructions

Al recibir un pedido de nuevo endpoint/módulo, seguir este orden:

1. **Verificar reutilización primero.** Antes de escribir código, confirmar cuáles de
   los componentes globales de la tabla anterior aplican. Nunca crear un wrapper de
   paginación, de respuesta, o una excepción nueva si ya existe un equivalente.
2. **Ubicar cada archivo según `references/clean-architecture.md`** (estructura por
   tipo técnico), no inventar una carpeta por caso de uso.
3. **Aplicar convenciones de nombres** de `references/naming-conventions.md`.
4. **Usar los templates de `templates/`** como base literal para Controller, Query
   paginada, Handler, Service, DTO y Validator.
5. **Errores:** el Handler nunca usa `try/catch`. Lanza la excepción de dominio
   correspondiente (`EntityNotFoundException`, `BusinessRuleException`, etc.) según
   `references/error-handling.md`. El Controller tampoco usa `try/catch`.
6. **Respuesta:** el Handler retorna únicamente `DTO`, `IReadOnlyCollection<DTO>`
   o `PaginatedResponse<DTO>`. Nunca construye `{ success, data, meta }` manualmente
   — eso es responsabilidad exclusiva de `ResponseWrappingMiddleware`
   (ver `references/api-response-format.md`).
7. **Nullability y SonarQube:** aplicar sin excepción
   `references/nullability-sonar-rules.md` (máximo 6 parámetros, sin `#nullable
   disable`, sin `!`, DTOs de respuesta siempre inicializados).
8. **Tests:** agregar tests según `references/testing.md` (Controllers + Scenarios).
9. **No sobre-ingeniería:** generar solo lo que el módulo pide. No agregar
   documentación, capas o abstracciones no solicitadas.

Reglas no negociables:
- Controllers "planos": binding → construir Query/Command → `_mediator.Send()` →
  `Ok(result)`. Cero validación, cero lógica, cero try/catch en el Controller.
- Toda Query paginada hereda de `PagedQuery<TResponse>`. Nunca redeclarar `Page`/`Limit`.
- Todo Validator paginado hereda de `PagedQueryValidator<T>`. Solo agregar reglas
  específicas del filtro (ej. `Name` largo máximo, `EstadoId > 0`).
- Ningún secreto se hardcodea en código ni en `appsettings.json` versionado.

## Resources

- `references/clean-architecture.md` — estructura de carpetas por tipo técnico y reglas de dependencia.
- `references/naming-conventions.md` — convenciones de nombres.
- `references/error-handling.md` — jerarquía real de excepciones y su mapeo a status HTTP.
- `references/api-response-format.md` — contrato de `ResponseWrappingMiddleware` (qué retorna el Handler vs qué arma el middleware).
- `references/security.md` — reglas OWASP, autenticación/autorización.
- `references/testing.md` — convenciones xUnit + estructura Controllers/Scenarios.
- `references/nullability-sonar-rules.md` — nullability estricta + límite de 6 parámetros + reglas Sonar.
- `templates/Controller.cs` — Controller plano con `[ApiController]`.
- `templates/PagedQuery.cs` y `templates/PagedQueryValidator.cs` — Query paginada reutilizando `PagedQuery<T>`.
- `templates/QueryHandler.cs` — Handler que delega en el Service.
- `templates/ServiceInterface.cs` y `templates/ServiceImplementation.cs` — capa de Infrastructure.
- `templates/Dto.cs` — DTO de respuesta con nullability correcta.
- `templates/EfConfiguration.cs` — configuración de EF Core para la entidad.
- `templates/ControllerTests.cs` y `templates/ScenarioTests.cs` — tests de integración.

Rutas relativas a `.agents/skills/dotnet-api-clean-architecture/`.
