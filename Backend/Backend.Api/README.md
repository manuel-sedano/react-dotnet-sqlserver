# Business API

## Already implemented

- `Program.cs` configures JWT Bearer, OIDC settings, API versioning, DI, Serilog, development Swagger and anonymous database health at `/health`.
- `Controllers/RegistrosController.cs` exposes `/api/v1/registros` and `/{id}` through MediatR. Read or write role can list/get; only write can create/update/delete.
- `Middleware/CorrelationIdMiddleware.cs`, `GlobalExceptionHandlerMiddleware.cs`, `RequestLoggingMiddleware.cs`, `SecurityHeadersMiddleware.cs` and `ResponseWrappingMiddleware.cs` provide shared tracing, safe errors, headers and response envelopes.
- `Constants/AuthorizationPolicies.cs` and Infrastructure authentication/role mapping centralize server authorization. JWT issuer and audience are validated independently of the BFF session.

## Edit here

- `Controllers/` for versioned endpoints, request binding and status codes. Extend the policy mapping deliberately when adding roles; check `Backend.Infrastructure/Extensions/` and `Backend.Infrastructure/Security/`.
- `Middleware/Helpers/` and `Filters/` only when changing a shared response contract. Coordinate any change with the [frontend client](../../web.bff.client/app/services/README.md).
- `Extensions/` and `Program.cs` for API-wide behavior; keep logging, exception handling and correlation before controller execution.

## Rules

- Authorize each business action on the server; the frontend guard and BFF session do not replace API policies. Never make business controllers anonymous for preview.
- Delegate use cases to Application; return `Ok(result)`, `CreatedAtAction(...)` or `NoContent()` as appropriate. Do not manually create an envelope around successful results; middleware supplies `data` and `meta`, including pagination metadata for list responses.
- Use the existing global exception mapping for validation and missing resources. Do not return stack traces, secrets or raw SQL errors to clients.
- Keep the API internal to the application network. Access via the [BFF](../../web.bff.Server/README.md); do not add browser CORS/token paths to bypass it. Follow the [backend architecture](../README.md) and the [environment contract](../../docs/environment.md).
