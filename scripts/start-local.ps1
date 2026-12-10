param([switch]$TrustCertificate, [switch]$PrepareOnly)
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
function New-LocalSecret {
    $bytes = New-Object byte[] 24
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
    return 'Aa1_' + ([System.BitConverter]::ToString($bytes).Replace('-', '').ToLowerInvariant())
}
$names = @('MSSQL_SA_PASSWORD','BFF_DB_PASSWORD','API_DB_PASSWORD','KEYCLOAK_ADMIN_PASSWORD','BFF_CLIENT_SECRET','DEMO_WRITER_PASSWORD','DEMO_READER_PASSWORD','DEMO_DENIED_PASSWORD','CERT_PASSWORD')
if (-not (Test-Path .env)) {
    $lines = $names | ForEach-Object { "$_=$(New-LocalSecret)" }
    [IO.File]::WriteAllLines((Join-Path (Get-Location).Path '.env'), [string[]]$lines, (New-Object System.Text.UTF8Encoding($false)))
}
$envValues = @{}
Get-Content .env | ForEach-Object {
    if ($_ -match '^([A-Z_]+)=(.*)$') { $envValues[$Matches[1]] = $Matches[2] }
}
foreach ($name in $names) {
    if ([string]::IsNullOrWhiteSpace($envValues[$name]) -or $envValues[$name] -notmatch '^[A-Za-z0-9_]{16,128}$') {
        throw "Missing or invalid $name in .env. Keep the generated values; no quotes or special characters other than underscore."
    }
}
$certDir = Join-Path (Get-Location).Path '.local\certs'
New-Item -ItemType Directory -Force -Path $certDir | Out-Null
$pfx = Join-Path $certDir 'localhost.pfx'
$cer = Join-Path $certDir 'localhost.cer'
if (-not (Test-Path $pfx) -or -not (Test-Path $cer)) {
    $cert = New-SelfSignedCertificate -DnsName 'localhost' -CertStoreLocation 'Cert:\CurrentUser\My' -FriendlyName 'YPF Template local HTTPS' -NotAfter (Get-Date).AddYears(1) -KeyExportPolicy Exportable
    $password = ConvertTo-SecureString $envValues['CERT_PASSWORD'] -AsPlainText -Force
    Export-PfxCertificate -Cert $cert -FilePath $pfx -Password $password | Out-Null
    Export-Certificate -Cert $cert -FilePath $cer | Out-Null
}
if ($TrustCertificate) {
    # Explicit opt-in: trust only this locally generated development certificate for this user.
    Import-Certificate -FilePath $cer -CertStoreLocation 'Cert:\CurrentUser\Root' | Out-Null
}
if ($PrepareOnly) { Write-Host 'Local .env and HTTPS certificate prepared.'; exit 0 }
& docker compose config --quiet
if ($LASTEXITCODE -ne 0) { throw 'Invalid Compose configuration.' }
& docker compose up --build -d
if ($LASTEXITCODE -ne 0) { throw 'Compose failed. Review docker compose ps -a and docker compose logs --tail=80.' }
& docker compose ps -a
Write-Host 'App: https://localhost:8443 | Keycloak: http://localhost:8080'
Write-Host 'Demo credentials: read local .env (DEMO_WRITER_PASSWORD / DEMO_READER_PASSWORD / DEMO_DENIED_PASSWORD).'
