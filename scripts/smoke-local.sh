#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
# Use the specific locally generated public certificate; never disable TLS verification.
cert=.local/certs/localhost.cer
[[ -f "$cert" ]] || { echo 'Run the local setup first.' >&2; exit 1; }
if ! grep -q 'BEGIN CERTIFICATE' "$cert"; then
  temp=$(mktemp)
  trap 'rm -f "$temp"' EXIT
  openssl x509 -inform DER -in "$cert" -out "$temp"
  cert="$temp"
fi
docker compose ps -a
curl --cacert "$cert" -fsS https://localhost:8443/health
code=$(curl --cacert "$cert" -sS -o /dev/null -w '%{http_code}' https://localhost:8443/bff/api/v1/registros)
[[ "$code" == 401 ]] || { echo "Expected anonymous 401 from BFF, got $code" >&2; exit 1; }
docker compose exec -T api curl -fsS http://localhost:8080/health
code=$(docker compose exec -T api curl -sS -o /dev/null -w '%{http_code}' http://localhost:8080/api/v1/registros)
[[ "$code" == 401 ]] || { echo "Expected anonymous 401 from API, got $code" >&2; exit 1; }
docker compose exec -T sqlserver /bin/bash -c 'SQLCMDPASSWORD="$MSSQL_SA_PASSWORD" /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -d YpfTemplate -Q "SELECT COUNT(*) AS Registros FROM dbo.Registro;"'
echo 'Health, SQL schema and anonymous 401 checks passed. Complete browser login/role/persistence tests in README.'
