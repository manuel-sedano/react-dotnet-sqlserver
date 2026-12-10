# Environment and configuration contract

## Already implemented

- The manual stack uses ignored `.env` and `.local/certs/`; the separate preview stack uses `.local/frida-preview/preview.env`, its own certificate pair, realm and Compose project. Credentials are generated locally and reused with their volumes. The template has no committed runtime secrets.
- Docker injects connection strings and identity settings; the frontend build receives only a public application label. The API and BFF read ASP.NET Core hierarchical configuration (`__` in environment keys).

## Edit here

| Variable or configuration key | Consumer | Visibility |
|---|---|---|
| `VITE_APP_NAME` | `Dockerfile.bff`, `web.bff.client/app/root.tsx`, `userContext.tsx` | Public, compiled into UI |
| `MSSQL_SA_PASSWORD`, `BFF_DB_PASSWORD`, `API_DB_PASSWORD` | Compose, SQL initializer, BFF/API | Secret, server/local only |
| `KEYCLOAK_ADMIN_PASSWORD`, `BFF_CLIENT_SECRET`, `DEMO_WRITER_PASSWORD`, `DEMO_READER_PASSWORD`, `DEMO_DENIED_PASSWORD` | Compose, local realm; client secret also BFF | Secret, server/local only |
| `CERT_PASSWORD` | Local certificate preparation and BFF Kestrel | Secret, server/local only |
| `ConnectionStrings__DbCache`, `ConnectionStrings__DefaultConnection`, `Database__Password` | BFF SQL ticket cache and API Infrastructure | Server only; strings/password may contain secrets |
| `Oidc__Authority`, `Oidc__ClientId`, `Oidc__BackchannelBaseUrl`, `Oidc__ClientSecret` | BFF `Program.cs` | Server configuration; client secret is secret |
| `OpenId__Authority`, `OpenId__BackchannelBaseUrl`, `OpenId__Audience`, `OpenId__RequireHttpsMetadata` | API authentication setup | Server configuration |
| `RoleMapping__ReadRole`, `RoleMapping__WriteRole`, `OpenId__RoleClaimType` | API role mapping, `appsettings*.json` | Server configuration |
| `Api__BaseUrl`, `Api__ApplicationId`, `DataProtection__KeysPath` | BFF `Program.cs` / proxy | Server configuration |
| `ASPNETCORE_Kestrel__Certificates__Default__Path`, `ASPNETCORE_Kestrel__Certificates__Default__Password` | BFF Kestrel | Server only; password secret |
| `PREVIEW_INSTANCE_ID`, `PREVIEW_BFF_PORT`, `PREVIEW_KEYCLOAK_PORT` | `scripts/preview.mjs`, Compose, BFF `Preview__InstanceId` | Local instance config, not secret |
| `PREVIEW_CERT_DIR`, `PREVIEW_REALM_FILE`, `PREVIEW_KEYCLOAK_ORIGIN`, `PREVIEW_OIDC_AUTHORITY` | Preview wrapper -> Compose | Local derived config |

## Rules

- Define a new configuration key in its owning subsystem, document whether it is public, and add only non-secret defaults or empty placeholders. Never put credentials into Vite variables, source code, agent instructions or the catalog.
- Do not share `.env`, `preview.env`, certificates, key files, tokens or `.local` across projects. Keep secrets and local artifacts out of Git. Do not regenerate credentials while reusing a database volume.
- Keep public OIDC URLs and internal addresses consistent; local HTTP IdP is allowed only in development. Do not disable TLS certificate verification for application clients or change frame-denial headers to work around preview. See [BFF](../web.bff.Server/README.md) and [local identity](../infra/keycloak/README.md).
