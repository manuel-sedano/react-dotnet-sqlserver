# Agent playbook

This is a reusable YPF application template, not a finished business application. Preserve the working authentication, network boundaries and SQL least privilege. The demonstration module `Registros` is the reference for new modules.

## Read before editing

- `.agents/skills/ypf-lineamientos/SKILL.md` routes the YPF standards; read the installed applicable skills and flag missing source material.
- Backend: `.agents/skills/dotnet-api-clean-architecture/SKILL.md` and its references.
- Frontend and BFF: `.agents/skills/react-mui-bff-frontend/SKILL.md`.
- `README.md` for local startup and verification; `docs/architecture.md` for boundaries; `docs/IMPLEMENTATION-STATUS.md` for actual test status and limitations.
- If present, `docs/TemplateUsageInstructions.md` provides the Coding Platform handoff. Do not invent missing catalog fields or runtime support.

## Monorepo map and new-module recipe

1. Define domain entities under `Backend/Backend.Domain`; keep invariants and no infrastructure dependencies.
2. Mirror `Backend/Backend.Application/Features/Registros/`: commands, queries, DTOs, validators and handlers by technical type. Reuse `PagedQuery`, `PagedQueryValidator`, `PaginatedResponse`, `ValidationBehavior`, `LoggingBehavior` and domain exceptions. Controllers bind requests and delegate to MediatR; never expose persistence entities or manually wrap successful responses.
3. Add service contract in Application and implementation/EF mapping in Infrastructure. Register services in `InfrastructureExtension`. Add ordered, idempotent SQL scripts under `infra/sql/migrations/` with explicit `USE`, `GO` and narrow `GRANT EXECUTE`. Never grant broad table access to the API runtime account. Preserve existing volumes and data.
4. Add versioned, authorized API controllers. Use server policies for every business operation. Do not add a proxy controller per module: `web.bff.Server/Controllers/ApiProxyController.cs` forwards JSON requests to the configured internal API only.
5. Extend the BFF's `TemplatePermissions` mapping and frontend navigation/route guard for new capabilities. Use `web.bff.client/app/services/apiClient.ts` for business requests; do not handle bearer tokens in React. Keep CSRF for all mutations, including logout. The UI guard is not a security boundary.
6. Add unit tests for validators/handlers and SQL integration tests where needed. Add frontend client/UI tests and verify the browser flow with writer/reader/denied accounts. Do not claim a test or security gate passed without executing it.

## Verification

From repository root, use the supported local flow in README. For a fast backend check run `dotnet test Backend/Backend.sln --filter "Category!=SqlServer"`. In `web.bff.client`, run `npm ci`, `npm run typecheck`, `npm test`, and `npm run build` using Node 22. Run the Compose test profile and smoke test for the integrated stack. Review NuGet/npm audits; the CI workflow is not evidence of corporate SonarQube compliance.

Never commit `.env`, `.local/`, certificates, generated outputs or tokens. Never weaken TLS, OIDC, CSRF or authorization to get a preview working. No RTDB or corporate deployment changes without explicit approval.
