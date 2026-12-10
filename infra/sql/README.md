# SQL Server schema and migrations

## Already implemented

- `init.sh` waits for existing databases to become available, then executes numbered idempotent scripts with `sqlcmd`, failing on SQL errors. `migrations/001_databases.sql` owns the databases/accounts, `002_session_cache.sql` the cache table, and `003_registro.sql` the sample business table and procedures.
- `DistCache.dbo.CacheData` holds session tickets; `YpfTemplate.dbo.Registro` is the business table. `ypf_bff` has narrow cache permissions; `ypf_api` gets execute grants on business procedures, not broad table access. `sa` is reserved for initialization.
- `Backend/Backend.Infrastructure/Services/RegistroService.cs` invokes parameterized stored procedures. `Registro_List` returns a bounded page and total count through an output parameter.

## Edit here

- Add the next numbered file in `migrations/` for a new module/schema revision, with explicit database context and batch separators. Extend the EF mapping under `Backend/Backend.Infrastructure/Persistence/Configurations/`, `AppDbContext.cs` and corresponding service contract.
- Use the [YPF SQL skill](../../.agents/skills/ypf-sql-database/SKILL.md) for naming and conventions. See [backend](../../Backend/README.md) and [testing](../../docs/testing.md).

## Rules

- Preserve existing data and use forward, rerunnable schema changes. Add new migration files for schema changes, never rewrite historical changes in a way that destroys existing data. Because all numbered scripts replay, ensure later files restore the final procedure definitions where earlier definitions differ.
- Use parameters, `CREATE OR ALTER` for procedures, guards for new objects, explicit `USE`/`GO`, and least-privilege execute grants. Do not grant `db_owner`, table-wide reads or DDL to runtime logins. Do not run EF migrations at API startup.
- Keep cache and business data separate. Do not use sequential IDs as business counters; SQL identity values may have gaps. Do not delete volumes or rotate local credentials to work around startup failures.
