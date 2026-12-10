# Authentication, session and capabilities

## Already implemented

- `../Program.cs` uses official ASP.NET Core OpenID Connect middleware with authorization code + PKCE, cookie authentication, server-side tickets and antiforgery. `SqlTicketStore.cs` stores protected tickets in the SQL distributed cache (`DistCache.dbo.CacheData`). The local session has a 30-minute lifetime without silent refresh.
- `AuthEndpoints.cs` maps `/.auth/login`, `/.auth/me`, `/.auth/csrf` and `/.auth/end-session`. The profile contains `id` (OIDC `sub`, a string), name, email, roles and permissions, not access or refresh tokens. Logout requires valid CSRF.
- `TemplatePermissions.cs` maps `api.read`/`api.write` to `registros.read`/`registros.write`. Read/write can view Registros; only write can mutate; denied can authenticate but has no Registros capability.
- The preview instance setting in `../Program.cs` suffixes session/CSRF/correlation/nonce cookie names and Data Protection application name for separate local checkouts. The ordinary manual stack keeps its existing names.

## Edit here

- Add UI capabilities in `TemplatePermissions.cs`, matching real API authorization policies and role mapping; connect them to the [frontend](../../web.bff.client/app/README.md).
- Extend IdP behavior in `../Program.cs` and `AuthEndpoints.cs` only when requirements demand it. See [local identity](../../infra/keycloak/README.md) and [configuration](../../docs/environment.md).

## Rules

- Keep the cookie host-only, Secure and HttpOnly; keep authorization code/PKCE, protected server-side tickets and CSRF. Do not add an access-token endpoint or localStorage token cache.
- Derive capabilities from authenticated server claims, never from request bodies. Do not synchronize a database user row unless a feature explicitly needs it; current login uses the IdP subject directly, not the unused legacy RBAC tables.
- Do not add silent refresh or alternate IdP behavior without security review. Local HTTP Keycloak and development cache/key configuration are not production defaults.
