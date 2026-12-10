# Convenciones de Nombres

## Reglas generales de C#

- `PascalCase`: clases, records, interfaces (con prefijo `I`), métodos, propiedades públicas.
- `camelCase`: variables locales, parámetros.
- `_camelCase`: campos privados.
- `UPPER_SNAKE_CASE`: constantes (`const`).
- Un archivo por tipo público. El nombre del archivo coincide exactamente con el
  nombre del tipo (`GetOrderByIdQuery.cs` contiene `GetOrderByIdQuery`).

## CQRS (Commands / Queries)

| Elemento | Convención | Ejemplo |
|---|---|---|
| Command | Verbo + Entidad + `Command` | `CreateOrderCommand` |
| CommandHandler | Nombre del Command + `Handler` | `CreateOrderCommandHandler` |
| CommandValidator | Nombre del Command + `Validator` | `CreateOrderCommandValidator` |
| Query | `Get`/`List`/`Search` + Entidad + `Query` | `GetOrderByIdQuery` |
| QueryHandler | Nombre de la Query + `Handler` | `GetOrderByIdQueryHandler` |
| Dto de respuesta | Entidad + `Dto` | `OrderDto` |

Verbos permitidos para Commands: `Create`, `Update`, `Delete`, `Activate`,
`Deactivate`, `Cancel`, `Approve`, `Reject`, u otro verbo de dominio explícito.
No usar verbos genéricos como `Process` o `Handle`.

## Entidades y Value Objects

- Entidad: sustantivo singular (`Order`, no `Orders`).
- Value Object: sustantivo o adjetivo que describe el valor (`Money`, `EmailAddress`).
- Enum: sustantivo singular, valores en PascalCase (`OrderStatus.Pending`).
- Excepción de dominio: Entidad + motivo + `Exception`
  (`OrderNotFoundException`, `InsufficientStockException`).

## Endpoints (Controllers)

- Clase de Controller: Entidad + `Controller` (`InstallationTypeController.cs`),
  decorada con `[ApiController]` y `[Route("api/v1/{modulo-en-kebab-case}")]`.
- Métodos de acción nombrados por la operación HTTP: `GetAll`, `GetById`,
  `Create`, `Update`, `Delete` (no repetir el nombre de la entidad si ya está
  en la ruta del Controller).
- Rutas HTTP en `kebab-case` y plural: `api/v1/installation-type`,
  `api/v1/installation-type/{id}`.
- El Controller solo construye el Command/Query y llama `_mediator.Send(...)`;
  cero lógica, cero validación, cero try/catch (ver `error-handling.md`).

## Carpetas por Módulo (estructura por tipo técnico)

- Nombre de módulo en singular y PascalCase, igual al nombre de la tabla/entidad
  principal: `InstallationType`, `Customer`, `Invoice`.
- Dentro del módulo, las carpetas son por **tipo técnico**, no por caso de uso:
  `Queries/`, `Handlers/Queries/`, `Handlers/Commands/`, `DTOs/`, `Validators/`.
  Ver `clean-architecture.md` para el árbol completo.

## Tests

- Clase de test: nombre del elemento bajo prueba + `Tests`
  (`CreateOrderCommandHandlerTests`).
- Método de test: `Metodo_Escenario_ResultadoEsperado`
  (`Handle_ProductoSinStock_LanzaInsufficientStockException`).

## Prohibido

- Abreviaturas ambiguas (`Mgr`, `Ctrl`, `Svc` está permitido solo como sufijo de
  interfaz de infraestructura: `IEmailSvc` no; usar `IEmailService` completo).
- Nombres genéricos sin contexto: `Manager`, `Helper`, `Util`, `Processor` sin
  calificar de qué es responsable.
- Prefijar clases con `C` o `Cls` (estilo legado).


## Convenciones de Naming

# Naming Conventions

## C#

PascalCase
- Classes
- Records
- Interfaces
- Methods
- Public Properties

camelCase
- Parameters
- Local variables

_camelCase
- Private fields

UPPER_SNAKE_CASE
- const

Un archivo por tipo público.

GetOrderByIdQuery.cs
→ contiene GetOrderByIdQuery

## Commands

CreateOrderCommand
UpdateOrderCommand
DeleteOrderCommand

## Command Handlers

CreateOrderCommandHandler

## Validators

CreateOrderCommandValidator

## Queries

GetOrderByIdQuery
ListOrdersQuery
SearchOrdersQuery

## Query Handlers

GetOrderByIdQueryHandler

## DTOs

OrderDto

## Entities

Order
Customer
Invoice

Siempre singular.

## Exceptions

OrderNotFoundException
InsufficientStockException

## Módulos

InstallationType
Customer
Invoice

PascalCase y singular.
