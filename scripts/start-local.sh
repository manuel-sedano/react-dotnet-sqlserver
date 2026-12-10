#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
umask 077
command -v openssl >/dev/null || { echo 'OpenSSL is required.' >&2; exit 1; }
keys=(MSSQL_SA_PASSWORD BFF_DB_PASSWORD API_DB_PASSWORD KEYCLOAK_ADMIN_PASSWORD BFF_CLIENT_SECRET DEMO_WRITER_PASSWORD DEMO_READER_PASSWORD DEMO_DENIED_PASSWORD CERT_PASSWORD)
if [[ ! -e .env ]]; then
  temp=$(mktemp .env.XXXXXX)
  trap 'rm -f "$temp"' EXIT
  for key in "${keys[@]}"; do printf '%s=Aa1_%s\n' "$key" "$(openssl rand -hex 24)" >> "$temp"; done
  mv "$temp" .env
  trap - EXIT
fi
for key in "${keys[@]}"; do
  value=$(grep -E "^${key}=" .env | cut -d= -f2- | tr -d '\r')
  [[ "$value" =~ ^[A-Za-z0-9_]{16,128}$ ]] || { echo "Missing or invalid $key in .env" >&2; exit 1; }
  if [[ "$key" == CERT_PASSWORD ]]; then export CERT_PASSWORD="$value"; fi
done
mkdir -p .local/certs
chmod 700 .local
# The container runs as a different non-root UID. Only the cert directory is mounted;
# the enclosing .local directory remains private on the host.
chmod 755 .local/certs
if [[ ! -f .local/certs/localhost.pfx || ! -f .local/certs/localhost.cer ]]; then
  temp=$(mktemp -d .local/cert.XXXXXX)
  trap 'rm -rf "$temp"' EXIT
  cat > "$temp/openssl.cnf" <<'CONF'
[req]
distinguished_name = dn
x509_extensions = extensions
prompt = no
[dn]
CN = localhost
[extensions]
subjectAltName = DNS:localhost,IP:127.0.0.1
basicConstraints = critical,CA:FALSE
keyUsage = critical,digitalSignature,keyEncipherment
extendedKeyUsage = serverAuth
CONF
  openssl req -x509 -newkey rsa:2048 -nodes -days 365 -config "$temp/openssl.cnf" -keyout "$temp/key.pem" -out "$temp/localhost.cer"
  openssl pkcs12 -export -inkey "$temp/key.pem" -in "$temp/localhost.cer" -out "$temp/localhost.pfx" -passout env:CERT_PASSWORD
  chmod 644 "$temp/localhost.pfx" "$temp/localhost.cer"
  mv "$temp/localhost.pfx" "$temp/localhost.cer" .local/certs/
  rm -rf "$temp"
  trap - EXIT
fi
unset CERT_PASSWORD value
if [[ "${1:-}" == --prepare ]]; then echo 'Local environment and certificate prepared; trust is not installed.'; exit 0; fi
if [[ $# -ne 0 ]]; then echo 'Usage: bash scripts/start-local.sh [--prepare]' >&2; exit 2; fi
docker compose config --quiet
docker compose up --build -d
docker compose ps -a
printf '\nApp: https://localhost:8443 | Keycloak: http://localhost:8080\nTrust the local certificate explicitly before opening the app. Demo passwords are in .env.\n'
