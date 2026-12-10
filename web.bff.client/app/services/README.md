# Typed frontend HTTP client

## Already implemented

- `apiClient.ts` exports `apiRequest<T>`, `getCsrfToken`, `ApiEnvelope<T>`, `PaginatedResponse<T>` and `ApiError`. The client validates relative versioned route shapes and forwards same-origin requests via `/bff/api/`.
- GET/HEAD are read-only; all mutations obtain `X-CSRF-TOKEN` from `/.auth/csrf`. 401 starts login, 403 becomes an access error, validation errors and correlation IDs are surfaced without exposing internal details. 204 is handled without parsing JSON.

## Edit here

- Define each new module's DTOs and calls around `apiRequest`; modify this client only for cross-cutting behavior. See `pages/registros.tsx` and `tests/apiClient.test.mjs` (under `web.bff.client/`) as working patterns.
- Coordinate new response formats with the [API](../../../Backend/Backend.Api/README.md) and [BFF](../../../web.bff.Server/README.md).

## Rules

- Pass paths like `v1/registros?page=1&limit=10`, never absolute URLs. Do not duplicate CSRF handling or store credentials in browser code.
- Consume the envelope (`data`, `meta`) rather than assuming raw arrays. Use AbortSignal for superseded requests; do not display aborts as failures.
- Present errors through accessible UI and the existing notification provider. Keep bearer tokens entirely server-side.

## Pattern

```ts
const result = await apiRequest<PaginatedResponse<Registro>>(
  `v1/registros?page=${page + 1}&limit=${limit}`, { signal });
```
