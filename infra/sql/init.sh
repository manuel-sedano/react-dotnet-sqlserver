#!/bin/bash
set -euo pipefail
# Limit interpolated values to a safe generated alphabet; no SQL quoting or shell injection.
for value in "$BFF_DB_PASSWORD" "$API_DB_PASSWORD"; do
  if [[ ! "$value" =~ ^[A-Za-z0-9_]{16,128}$ ]]; then
    echo 'Use generated local DB passwords (16-128 letters, digits, underscores).' >&2
    exit 1
  fi
done
export SQLCMDPASSWORD="$MSSQL_SA_PASSWORD"
# The engine can answer SELECT 1 before existing user databases finish startup.
# On a fresh volume the databases need not exist yet; migrations create them.
readiness_sql="
SET NOCOUNT ON;
IF EXISTS (SELECT 1 FROM sys.databases WHERE name IN (N'DistCache', N'YpfTemplate') AND state <> 0)
    THROW 50002, 'Template databases are not online yet.', 1;
IF DB_ID(N'DistCache') IS NOT NULL
    EXEC(N'USE [DistCache]; SELECT TOP (1) name FROM sys.tables;');
IF DB_ID(N'YpfTemplate') IS NOT NULL
    EXEC(N'USE [YpfTemplate]; SELECT TOP (1) name FROM sys.tables;');
"
ready=0
for attempt in {1..30}; do
  if /opt/mssql-tools18/bin/sqlcmd -S sqlserver,1433 -U sa -d master -C -b -l 5 -t 5 -Q "$readiness_sql" >/dev/null 2>&1; then
    ready=1
    break
  fi
  echo "Waiting for SQL Server database recovery ($attempt/30)..."
  sleep 2
done
if [[ "$ready" != 1 ]]; then
  echo 'SQL Server databases did not become ready. Check SQL Server logs before retrying.' >&2
  /opt/mssql-tools18/bin/sqlcmd -S sqlserver,1433 -U sa -d master -C -b -l 5 -t 5 -Q "$readiness_sql" || true
  exit 1
fi
# Each migration is idempotent and declares its own database context.
export LC_ALL=C
for migration in /init/migrations/[0-9][0-9][0-9]_*.sql; do
  /opt/mssql-tools18/bin/sqlcmd -S sqlserver,1433 -U sa -C -b -i "$migration" \
    -v BFF_DB_PASSWORD="$BFF_DB_PASSWORD" API_DB_PASSWORD="$API_DB_PASSWORD"
done
# Verify both service accounts can access their own database after initialization.
SQLCMDPASSWORD="$BFF_DB_PASSWORD" /opt/mssql-tools18/bin/sqlcmd -S sqlserver,1433 -U ypf_bff -d DistCache -C -b -Q 'SELECT TOP (1) Id FROM dbo.CacheData;'
SQLCMDPASSWORD="$API_DB_PASSWORD" /opt/mssql-tools18/bin/sqlcmd -S sqlserver,1433 -U ypf_api -d YpfTemplate -C -b -Q 'EXEC dbo.Registro_Select;'
