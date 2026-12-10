# Template usage

Map for an AI agent editing this repository. Open the linked topic before changing that area. Read [AGENTS.md](../AGENTS.md) for the cross-stack playbook and applicable YPF skills.

## Layout

```text
web.bff.client/app/              React SPA, theme, shell, routes and feature views
web.bff.client/app/services/     shared typed HTTP client
web.bff.client/tests/            frontend client tests
web.bff.Server/                 ASP.NET Core BFF, same-origin proxy and static SPA
web.bff.Server/Auth/            OIDC, server-side session and UI capabilities
Backend/Backend.Api/             versioned business endpoints and middleware
Backend/Backend.Application/     CQRS use cases, DTOs, validation and contracts
Backend/Backend.Domain/          business entities and invariants
Backend/Backend.Infrastructure/  EF Core, SQL services and API identity mapping
Backend/Test/                    xUnit unit and SQL integration tests
infra/sql/                       numbered SQL migrations, procedures and grants
infra/keycloak/                  local identity realm and clients
infra/oidc/                      local public-to-internal OIDC backchannel
scripts/                         manual local and preview lifecycle helpers
.agents/skills/                  installed YPF and development skills
docs/                            handoff, architecture and verification context
```

## Already implemented

### UI and identity

- **React SPA shell** - `root.tsx` provides Material UI theme, navigation, user context and notification provider; `pages/registros.tsx` implements a paginated CRUD view. Extend the shell instead of scaffolding a new frontend. [Frontend](../web.bff.client/app/README.md)
- **Shared HTTP client** - `apiClient.ts` handles versioned JSON requests, CSRF, status errors and typed pagination using same-origin BFF routes. [Client](../web.bff.client/app/services/README.md)
- **Server-side session and capabilities** - `AuthEndpoints`, `SqlTicketStore` and `TemplatePermissions` implement OIDC login/logout, server-held tokens and read/write UI capabilities; route guards complement server policies. [Authentication](../web.bff.Server/Auth/README.md)
- **Generic BFF proxy** - `ApiProxyController` forwards bounded authenticated JSON to the configured API, including query strings and tracing, so compatible new business routes need no additional proxy. [BFF](../web.bff.Server/README.md)

### Business and data

- **CQRS reference module** - Registros uses MediatR, FluentValidation, DTOs, handlers, a service contract and EF-backed stored procedures. Shared pagination and domain exceptions are already implemented. [Backend](../Backend/README.md)
- **Versioned API** - `RegistrosController`, JWT policies and response/exception/correlation middleware supply the HTTP contract. [API](../Backend/Backend.Api/README.md)
- **SQL persistence** - `DistCache` and `YpfTemplate` have separate runtime logins, ordered idempotent SQL initialization and a reference table/procedures with server-side pagination. [SQL](../infra/sql/README.md)
- **Local IdP** - Keycloak realm, confidential BFF client, API audience, roles and demo users implement real OIDC rather than simulated authentication; corporate IdP integration is not included. [Identity](../infra/keycloak/README.md)

### Verification and configuration

- **Automated verification** - xUnit, real SQL integration tests, Node HTTP-client tests, smoke scripts and CI provide complementary checks. [Testing](testing.md)
- **Local configuration** - generated secrets and certificates stay out of Git; Docker provides the service configuration, and a separate checkout-scoped preview runtime is available for validation. [Environment](environment.md)

## Where to build

1. **Add a business module** - mirror `Features/Registros` for use cases and DTOs, add the Domain entity and Infrastructure service implementation. [Backend](../Backend/README.md)
2. **Extend the schema** - add a numbered idempotent migration with parameterized procedures, narrow grants and matching EF configuration. [SQL](../infra/sql/README.md)
3. **Expose business operations** - add versioned authorized actions delegating to MediatR and reuse the generic BFF. [API](../Backend/Backend.Api/README.md)
4. **Build a new view** - add a feature page, register the route and menu entry, and use the shared typed client. [Frontend](../web.bff.client/app/README.md)
5. **Extend authorization** - map real server roles to new capabilities and keep the IdP/API/BFF/UI contracts consistent. [Authentication](../web.bff.Server/Auth/README.md)
6. **Add regression coverage** - test validators and handlers, SQL procedures and grants, client behavior and the role-based browser flow. [Testing](testing.md)

## Working constraints

- **Keep dependencies directed inward, with DTO boundaries and MediatR use cases.** [Backend](../Backend/README.md)
- **Keep browser requests same-origin through the authenticated BFF and preserve server authorization, CSRF and TLS.** [BFF](../web.bff.Server/README.md)
- **Keep UI capabilities derived from authenticated server identity, never client input.** [Authentication](../web.bff.Server/Auth/README.md)
- **Keep feature state and asynchronous requests bounded to the owning view and shared client.** [Frontend](../web.bff.client/app/README.md)
- **Preserve existing SQL data with ordered migrations and least-privilege runtime accounts.** [SQL](../infra/sql/README.md)
- **Keep secrets server-only and instance-specific, and preserve the public issuer/internal backchannel distinction.** [Environment](environment.md)
