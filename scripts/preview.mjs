// Local Coding Platform lifecycle. Deliberately separate from the manual Compose stack.
import { createHash, randomBytes, X509Certificate } from 'node:crypto';
import { spawn, spawnSync } from 'node:child_process';
import { existsSync, mkdirSync, readFileSync, realpathSync, writeFileSync, mkdtempSync, renameSync, rmSync, chmodSync } from 'node:fs';
import { createServer } from 'node:net';
import { get } from 'node:https';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = realpathSync(resolve(dirname(fileURLToPath(import.meta.url)), '..'));
const id = createHash('sha256').update(process.platform === 'win32' ? root.toLowerCase() : root).digest('hex').slice(0, 16);
const project = `ypf-preview-${id}`;
const local = join(root, '.local', 'frida-preview');
const envPath = join(local, 'preview.env');
const certDir = join(local, 'certs');
const pfx = join(certDir, 'localhost.pfx');
const cer = join(certDir, 'localhost.cer');
const realmPath = join(local, 'realm-export.json');
const secretKeys = ['MSSQL_SA_PASSWORD', 'BFF_DB_PASSWORD', 'API_DB_PASSWORD', 'KEYCLOAK_ADMIN_PASSWORD', 'BFF_CLIENT_SECRET', 'DEMO_WRITER_PASSWORD', 'DEMO_READER_PASSWORD', 'DEMO_DENIED_PASSWORD', 'CERT_PASSWORD'];
const newSecret = () => `Aa1_${randomBytes(24).toString('hex')}`;

function exec(file, args, { env = process.env, quiet = false } = {}) {
  const result = spawnSync(file, args, { cwd: root, env, stdio: quiet ? 'ignore' : 'inherit', windowsHide: true });
  if (result.error || result.status !== 0) throw new Error(`${file} failed (${result.error?.code ?? result.status ?? result.signal}).`);
}
function readState() {
  const rows = readFileSync(envPath, 'utf8').split(/\r?\n/).filter(Boolean);
  const state = Object.fromEntries(rows.map(line => {
    const match = /^([A-Z_]+)=([A-Za-z0-9_]+)$/.exec(line);
    if (!match) throw new Error('Invalid preview.env; preserve this file with the preview volumes.');
    return [match[1], match[2]];
  }));
  if (state.PREVIEW_INSTANCE_ID !== id) throw new Error('Preview belongs to another checkout. Do not copy .local between apps.');
  for (const key of secretKeys) if (!/^[A-Za-z0-9_]{16,128}$/.test(state[key] ?? '')) throw new Error(`Missing or invalid ${key} in preview.env.`);
  for (const key of ['PREVIEW_BFF_PORT', 'PREVIEW_KEYCLOAK_PORT']) {
    if (!/^\d+$/.test(state[key] ?? '') || Number(state[key]) < 1024 || Number(state[key]) > 65535) throw new Error(`Invalid ${key} in preview.env.`);
  }
  if (state.PREVIEW_BFF_PORT === state.PREVIEW_KEYCLOAK_PORT) throw new Error('Preview ports must differ.');
  return state;
}
function reservePort() {
  return new Promise((resolve, reject) => {
    const server = createServer();
    server.once('error', reject);
    server.listen(0, '127.0.0.1', () => resolve(server));
  });
}
async function newState() {
  const a = await reservePort();
  try {
    const b = await reservePort();
    try {
      const state = { PREVIEW_INSTANCE_ID: id, PREVIEW_BFF_PORT: String(a.address().port), PREVIEW_KEYCLOAK_PORT: String(b.address().port) };
      for (const key of secretKeys) state[key] = newSecret();
      return state;
    } finally { b.close(); }
  } finally { a.close(); }
}
function makeCertificate(state) {
  if (existsSync(pfx) && existsSync(cer)) return;
  // Do not silently replace just one part of a certificate pair.
  if (existsSync(pfx) || existsSync(cer)) throw new Error('Incomplete preview certificate pair. Restore both files or explicitly remove both and trust a new certificate.');
  const temp = mkdtempSync(join(local, 'cert-'));
  try {
    const tempPfx = join(temp, 'localhost.pfx');
    const tempCer = join(temp, 'localhost.cer');
    const env = { ...process.env, CERT_PASSWORD: state.CERT_PASSWORD, PREVIEW_CERT_PFX: tempPfx, PREVIEW_CERT_CER: tempCer };
    if (process.platform === 'win32') {
      // Native Windows certificate generation. No import into the Root trust store.
      const command = `$ErrorActionPreference='Stop'; $cert=New-SelfSignedCertificate -DnsName 'localhost' -CertStoreLocation 'Cert:\\CurrentUser\\My' -FriendlyName 'YPF Frida local preview' -NotAfter (Get-Date).AddYears(1) -KeyExportPolicy Exportable; $password=ConvertTo-SecureString $env:CERT_PASSWORD -AsPlainText -Force; Export-PfxCertificate -Cert $cert -FilePath $env:PREVIEW_CERT_PFX -Password $password | Out-Null; Export-Certificate -Cert $cert -FilePath $env:PREVIEW_CERT_CER | Out-Null`;
      exec('powershell.exe', ['-NoProfile', '-NonInteractive', '-EncodedCommand', Buffer.from(command, 'utf16le').toString('base64')], { env });
    } else {
      const config = join(temp, 'openssl.cnf');
      const key = join(temp, 'key.pem');
      writeFileSync(config, '[req]\ndistinguished_name=dn\nx509_extensions=extensions\nprompt=no\n[dn]\nCN=localhost\n[extensions]\nsubjectAltName=DNS:localhost,IP:127.0.0.1\nbasicConstraints=critical,CA:FALSE\nkeyUsage=critical,digitalSignature,keyEncipherment\nextendedKeyUsage=serverAuth\n', { mode: 0o600 });
      exec('openssl', ['req', '-x509', '-newkey', 'rsa:2048', '-nodes', '-days', '365', '-config', config, '-keyout', key, '-out', tempCer], { env, quiet: true });
      exec('openssl', ['pkcs12', '-export', '-inkey', key, '-in', tempCer, '-out', tempPfx, '-passout', 'env:CERT_PASSWORD'], { env, quiet: true });
      // Container runs as non-root; the host parent directory is private.
      chmodSync(tempPfx, 0o644); chmodSync(tempCer, 0o644);
    }
    renameSync(tempPfx, pfx); renameSync(tempCer, cer);
  } finally { rmSync(temp, { recursive: true, force: true }); }
}
function composeEnv(state) {
  return { ...process.env, ...state,
    PREVIEW_CERT_DIR: './.local/frida-preview/certs',
    PREVIEW_REALM_FILE: './.local/frida-preview/realm-export.json',
    PREVIEW_KEYCLOAK_ORIGIN: `http://localhost:${state.PREVIEW_KEYCLOAK_PORT}`,
    PREVIEW_OIDC_AUTHORITY: `http://localhost:${state.PREVIEW_KEYCLOAK_PORT}/realms/${project}`,
  };
}
const composeArgs = ['compose', '--project-directory', root, '--env-file', envPath, '-p', project, '-f', join(root, 'docker-compose.yml')];
function compose(state, ...args) { exec('docker', [...composeArgs, ...args], { env: composeEnv(state) }); }
async function prepare() {
  mkdirSync(certDir, { recursive: true, mode: 0o700 });
  if (process.platform !== 'win32') { chmodSync(local, 0o700); chmodSync(certDir, 0o755); }
  if (!existsSync(envPath)) {
    const state = await newState();
    try { writeFileSync(envPath, Object.entries(state).map(([key,value]) => `${key}=${value}`).join('\n') + '\n', { mode: 0o600, flag: 'wx' }); }
    catch (error) { if (error.code !== 'EEXIST') throw error; }
  }
  const state = readState();
  makeCertificate(state);
  const realm = JSON.parse(readFileSync(join(root, 'infra/keycloak/realm-export.json'), 'utf8'));
  realm.realm = project;
  const client = realm.clients.find(c => c.clientId === 'ypf-template-bff');
  if (!client) throw new Error('Missing BFF client in the realm template.');
  const origin = `https://localhost:${state.PREVIEW_BFF_PORT}`;
  client.rootUrl = origin;
  client.redirectUris = [`${origin}/signin-oidc`];
  client.webOrigins = [origin];
  client.attributes['post.logout.redirect.uris'] = `${origin}/signout-callback-oidc`;
  // Preserve Keycloak's env placeholders; no real password is written into realm JSON.
  writeFileSync(realmPath, JSON.stringify(realm, null, 2) + '\n', { mode: 0o644 });
  console.log(`Preview prepared: ${project}. Credentials: .local/frida-preview/preview.env`);
  console.log('HTTPS requires explicit trust of .local/frida-preview/certs/localhost.cer. No trust was installed.');
  return state;
}
function checkHttps(state) {
  const ca = new X509Certificate(readFileSync(cer)).toString();
  return new Promise((resolve, reject) => {
    const req = get({ hostname: 'localhost', family: 4, port: Number(state.PREVIEW_BFF_PORT), path: '/health', ca, timeout: 5000 }, res => {
      res.resume();
      if (res.statusCode === 200) resolve(); else reject(new Error(`HTTPS health returned ${res.statusCode}.`));
    });
    req.once('error', reject);
    req.once('timeout', () => req.destroy(new Error('HTTPS health timed out.')));
  });
}
async function main() {
  const mode = process.argv[2];
  if (process.argv.length !== 3 || !['--prepare', '--run', '--stop'].includes(mode)) throw new Error('Usage: node scripts/preview.mjs --prepare|--run|--stop');
  if (mode === '--stop') {
    if (!existsSync(envPath)) return;
    compose(readState(), 'down'); // Keep data and never touch the manual project.
    return;
  }
  const state = await prepare();
  if (mode === '--prepare') return;
  compose(state, 'config', '--quiet');
  try {
    // Compose v2 waits for healthy dependencies and the successful SQL oneshot.
    // A port race fails explicitly; never change stored ports behind an existing realm.
    compose(state, 'up', '--build', '--wait', '--wait-timeout', '360', 'bff');
    await checkHttps(state); // Verify using the exact certificate; TLS stays enabled.
    console.log(`Local BFF ready: https://localhost:${state.PREVIEW_BFF_PORT}`);
    console.log('Use a top-level browser tab. The BFF intentionally forbids iframe embedding.');
    // Stay alive for Frida; its stopCommand handles Compose teardown after killing this process.
    const child = spawn('docker', [...composeArgs, 'logs', '-f', '--tail=20', 'bff', 'api'], { cwd: root, env: composeEnv(state), stdio: 'inherit', windowsHide: true });
    const code = await new Promise((resolve, reject) => { child.once('error', reject); child.once('close', resolve); });
    if (code !== 0) throw new Error('Preview log follower stopped unexpectedly.');
  } catch (error) {
    console.error('Preview startup failed. Inspect the project logs; stopping its containers without deleting volumes.');
    try { compose(state, 'down'); } catch { console.error('Run the preview --stop command to clean up this project.'); }
    throw error;
  }
}
main().catch(error => { console.error(error.message); process.exitCode = 1; });
