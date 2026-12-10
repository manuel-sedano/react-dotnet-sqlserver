# Coding Platform preview (local development)

The catalog runtime prepares a separate Compose project per checkout and follows its logs as a long-running service. It preserves the manual stack and uses two dynamically chosen loopback ports, independent SQL and Keycloak volumes, credentials, certificate, realm and BFF cookie names. It is a proposed runtime requiring Windows/Docker/Frida validation, not a deployment recipe.

Requirements: Node 22, running Docker Desktop (Linux containers) or Docker Engine, Compose v2 with `up --wait`; Windows uses Windows PowerShell certificate commands; macOS/Linux require OpenSSL. The SQL Server image must be supported by the host architecture (Apple Silicon may need x86-64 emulation; not validated). No trust-store import is performed by the runtime.

From repository root:

```text
node scripts/preview.mjs --prepare
node scripts/preview.mjs --run
node scripts/preview.mjs --stop
```

`--prepare` creates ignored `.local/frida-preview/preview.env`, `certs/localhost.pfx`, `certs/localhost.cer` and `realm-export.json`. It reuses existing generated values and does not start Docker. Read demo credentials locally from `preview.env`, not the manual `.env`. Keep this directory with its volumes. A port collision after allocation is reported by Docker; do not silently change ports of a persisted realm. `--run` prints `Local BFF ready: https://localhost:<port>` only after Compose readiness and a certificate-validated HTTPS health check. It remains active following API/BFF logs. `--stop` tears down only that preview project's containers and networks, preserving volumes. If you interrupt a manual run, execute `--stop` explicitly in a second terminal. Use the same checkout path; moving/copying preview state is not supported.

## Explicit trust on Windows

Review the locally generated certificate and, if allowed by organizational policy, trust it for your current user. This is optional and requires your explicit approval; never import an unknown certificate. From CMD in the checkout:

```cmd
certutil -dump .local\frida-preview\certs\localhost.cer
powershell -NoProfile -Command "Import-Certificate -FilePath '.local\frida-preview\certs\localhost.cer' -CertStoreLocation 'Cert:\CurrentUser\Root' | Out-Null"
```

On macOS/Linux use the approved local certificate trust mechanism. Restart Frida if its TLS client has cached trust roots. Do not use insecure TLS flags. Frida's HTTPS readiness may still fail depending on the platform TLS backend; validate it in the actual desktop app.

## Known Live Preview blocker

The reference Coding Platform checkout (`frida-coding-platform-dev (27)`) probes a `discovered` URL from process logs via reqwest with certificate verification, and renders the result in a sandboxed iframe (`components/ai-elements/web-preview.tsx`). The BFF deliberately sets `X-Frame-Options: DENY` and CSP `frame-ancestors 'none'`; an embedded preview is expected to be blocked even when HTTPS readiness passes. Keycloak authentication may also reject embedded login or third-party cookies. Use **Open in browser** in Coding Platform if readiness succeeds, or open the printed HTTPS URL directly. A fully embedded preview requires an approved platform-level design (for example a top-level webview/navigation with reviewed identity flow), not a template change disabling security. The catalog does not claim embedded preview support.

## Before production catalog registration

Validate install, start, stop, second start with persisted data, and writer/reader/denied in a fresh checkout using the preview credentials; verify that the manual stack remains unaffected. Confirm HTTPS readiness in the actual Frida version and external browser login. Treat any RTDB node as a candidate until authorized and the limitations are accepted. No corporate deployment, SonarQube or dependency-audit approval is implied.
