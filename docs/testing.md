# Verification patterns

## Already implemented

- `Backend/Test/Backend.UnitTests/` uses xUnit and Moq for validation behaviors, exception responses and Registros validators/handlers. `Registros/RegistroTests.cs` is the module reference.
- `Backend/Test/Backend.IntegrationTests/RegistroSqlTests.cs` checks a real SQL CRUD round trip, pagination and restricted permissions. The SQL category is separated from fast unit tests; the Compose test profile sets `REQUIRE_SQL_TESTS=1` so missing configuration fails instead of silently skipping real SQL verification.
- `web.bff.client/tests/apiClient.test.mjs` uses Node's test runner to exercise the shared client; the frontend manifest also defines typecheck and build.
- `scripts/smoke-local.ps1` and `scripts/smoke-local.sh` check manual-stack health, anonymous 401 and the SQL schema. `.github/workflows/ci.yml` covers build, fast tests, coverage collection and dependency checks; it is not a corporate SonarQube certification.

## Edit here

- Mirror `Registros/RegistroTests.cs` for new commands, validators, pagination and exceptions. Use explicit request types in FluentValidation calls to avoid ambiguous overloads.
- Add real SQL tests when adding procedures or permission changes; retain the SQL test category and the strict Compose profile. Use temporary test data and clean it up.
- Add client tests under `web.bff.client/tests/` for error, pagination and CSRF behavior. Add UI/browser tests if introducing complex interaction.

## Rules

- Quick verification: `dotnet test Backend/Backend.sln --filter "Category!=SqlServer"`; frontend scripts `npm run typecheck`, `npm test` and `npm run build` (from `web.bff.client`). These are checks, not provisioning instructions.
- Verify authenticated writer/reader/denied behavior, direct protected URLs, actual server-side 403 and invalid CSRF, validation errors, multiple pages and persistence when editing affected areas. UI restrictions alone do not verify API authorization.
- Never claim tests, dependency audits or a Quality Gate passed without evidence. The real SQL integration, browser checks and smoke tests have distinct scope. See [implementation status](IMPLEMENTATION-STATUS.md) for the latest recorded validation.
