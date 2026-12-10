$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
& docker.exe compose ps -a
if ($LASTEXITCODE -ne 0) { throw 'Docker Compose status check failed.' }
& curl.exe --fail --silent --show-error https://localhost:8443/health
if ($LASTEXITCODE -ne 0) { throw 'BFF or SQL cache health check failed (trust the local certificate first).' }
$code = & curl.exe --silent --output NUL --write-out '%{http_code}' https://localhost:8443/bff/api/v1/registros
if ($LASTEXITCODE -ne 0 -or $code -ne '401') { throw "Expected 401 for anonymous request, received $code" }
& docker.exe compose exec -T api curl -fsS http://localhost:8080/health
if ($LASTEXITCODE -ne 0) { throw 'API or business database health check failed.' }
$code = & docker.exe compose exec -T api curl -s -o /dev/null -w '%{http_code}' http://localhost:8080/api/v1/registros
if ($LASTEXITCODE -ne 0 -or $code -ne '401') { throw "Expected 401 directly at API, received $code" }
# Encode the SQL text to avoid Windows PowerShell/native argument quoting issues.
$sql = 'SET NOCOUNT ON;' + "`n" + 'SELECT COUNT(*) AS Registros FROM dbo.Registro;' + "`n" + 'GO' + "`n"
$sqlBase64 = [Convert]::ToBase64String([Text.Encoding]::ASCII.GetBytes($sql))
$sqlCheck = 'set -o pipefail; printf %s ' + $sqlBase64 + ' | base64 -d | SQLCMDPASSWORD=$MSSQL_SA_PASSWORD /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -d YpfTemplate'
& docker.exe compose exec -T sqlserver /bin/bash -c $sqlCheck
if ($LASTEXITCODE -ne 0) { throw 'SQL initialization verification failed.' }
Write-Host 'Health, SQL schema and anonymous 401 checks passed. Complete the browser login/role/persistence tests in README.'
