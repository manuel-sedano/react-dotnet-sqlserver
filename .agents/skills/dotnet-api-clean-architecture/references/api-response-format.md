# Formato de Respuesta — Contrato de `ResponseWrappingMiddleware`

## Regla central

**El Handler y el Controller nunca construyen `{ success, data, meta }` ni
`{ data, meta, errors }` manualmente.** `ResponseWrappingMiddleware` (vía
`ResponseEnveloper` en `Backend.Api.Middleware.Helpers`) intercepta el body de la
respuesta HTTP y lo envuelve automáticamente según el tipo de dato detectado.

## Qué debe retornar el Handler (y por lo tanto el Controller)

El Handler retorna **únicamente uno de estos tres tipos**:

1. Un DTO simple: `Task<InstallationTypeDto>`
2. Una colección simple (no paginada): `Task<IReadOnlyCollection<InstallationTypeDto>>`
3. Una respuesta paginada: `Task<PaginatedResponse<InstallationTypeDto>>`

El Controller solo hace `return Ok(result);` (o `Created(...)` para un POST). Nunca
instancia `ApiResponse<T>`, `CountMeta`, `PaginationMeta` ni `OperationMeta` — esas
clases las usa exclusivamente el middleware.

## Cómo detecta y envuelve el middleware (`ResponseEnveloper`)

| Tipo de dato detectado | Envelope resultante | Metadata |
|---|---|---|
| Objeto simple (DTO) | `{ data, meta, errors: null }` | `OperationMeta` si status 201 (Created); si no, solo `TraceId` |
| Array/colección | `{ data, meta, errors: null }` | `CountMeta { Count, TraceId }` |
| Objeto con `data`, `page`, `limit`, `total` (paginado) | `{ data, meta, errors: null }` | `PaginationMeta { Page, Limit, Total, TotalPages, TraceId }` |
| Body vacío | `{ data: null, meta, errors: null }` | metadata según status |

`TotalPages` lo calcula `PaginationMeta` internamente — el Handler nunca lo calcula
ni lo asigna manualmente.

## Ejemplo — Controller de listado paginado

```csharp
[HttpGet]
public async Task<IActionResult> GetAll([FromQuery] GetAllInstallationTypeQuery query, CancellationToken ct)
{
    var result = await _mediator.Send(query, ct);
    return Ok(result);
}
```

`result` es un `PaginatedResponse<InstallationTypeDto>`. El middleware detecta las
propiedades `Data`/`Page`/`Limit`/`Total` y construye el envelope final con `meta`
incluyendo `totalPages` y `traceId`. El Controller no toca ese formato.

## Prohibido

- Crear un DTO propio con propiedades `Success`, `Data`, `Meta` dentro de
  `Application/Features/{MODULO}/DTOs/`. El ejemplo de RESPONSE final que entrega
  un stakeholder (con `success`, `data`, `meta`) describe el **formato final en el
  wire**, no lo que debe modelar el DTO del Handler.
- Calcular `TotalPages` a mano en el Handler o Service.
- Instanciar `ApiResponse<T>` o cualquier `*Meta` fuera del middleware.
