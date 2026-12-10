# Backend: Clean Architecture and CQRS

## Already implemented

- Four .NET 10 projects separate HTTP (`Backend.Api`), use cases (`Backend.Application`), domain (`Backend.Domain`) and persistence/security (`Backend.Infrastructure`). `Test/` contains unit and SQL integration tests.
- `Backend.Application/Features/Registros/` is the reference module: commands, queries, DTOs, handlers and validators grouped by technical responsibility. MediatR dispatches requests; `ValidationBehavior` and `LoggingBehavior` apply cross-cutting behavior.
- `Common/Pagination` provides `PagedQuery<T>`, `PagedQueryValidator<T>` and `PaginatedResponse<T>`; the API wraps the result automatically.
- `IRegistroService` is implemented by `RegistroService` in Infrastructure, registered in `InfrastructureExtension`. It invokes parameterized SQL stored procedures and maps the domain entity to `RegistroDto`.
- `ICurrentUserService` exposes server-validated identity; `CreateRegistroHandler` uses the `sub` claim for audit attribution.

## Edit here

- `Backend.Domain/` for domain invariants and entities, with no dependency on infrastructure.
- `Backend.Application/Features/<Module>/` for new commands, queries, DTOs, handlers and validators. Mirror Registros, not legacy unused RBAC classes.
- `Backend.Application/Common/Interfaces/` for persistence/service contracts; `Backend.Infrastructure/Services/` for implementations. Extend registration in `Backend.Infrastructure/Extensions/InfrastructureExtension.cs`.
- `Backend.Api/Controllers/` for HTTP entry points; read [API](Backend.Api/README.md).
- `Backend.Infrastructure/Persistence/` and [`infra/sql/`](../infra/sql/README.md) for schema changes. See [testing](../docs/testing.md).

## Rules

- Keep dependencies directed inward: API composes Application and Infrastructure; Infrastructure implements Application contracts; Application depends on Domain. Domain never depends on EF, MVC or Infrastructure.
- Use `ISender` from controllers. Return DTOs, not tracked entities; use FluentValidation and the existing pipeline instead of duplicating validation. Use `EntityNotFoundException` for missing resources and domain exceptions for business errors.
- Use `PagedQuery<T>` and its validator for lists with unbounded growth; default page 1, limit 10, allowed limit 1–100. Perform pagination/count in SQL, not by loading the whole table.
- Keep identity and audit attribution server-side; do not trust user-supplied IDs as the acting user. `ApplicationUser`, `Role` and `UserRole` are legacy reference models, not a functioning database-backed login or RBAC system.
- Follow the installed [Clean Architecture skill](../.agents/skills/dotnet-api-clean-architecture/SKILL.md) and [YPF lineamientos](../.agents/skills/ypf-lineamientos/SKILL.md). Keep versions aligned across directly referenced Microsoft packages and resolve downgrade errors rather than suppressing them.
