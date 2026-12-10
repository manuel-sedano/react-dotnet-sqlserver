# Local OIDC identity

## Already implemented

- `realm-export.json` defines local realm `ypf-template`, confidential BFF client `ypf-template-bff`, API audience `ypf-template-api`, PKCE S256, realm role claim `roles`, `api.read` and `api.write`. Three demo users cover write, read and denied cases; passwords are environment placeholders.
- `docker-compose.yml` exposes Keycloak only on loopback and keeps API/BFF backchannel access on `keycloak:8080`. `../oidc/LocalBackchannelHandler.cs` rewrites requests to that internal host while retaining the public authority for token issuer validation.
- `scripts/preview.mjs` derives a separate local realm, public ports and callback URLs for each preview checkout. Manual development continues using the original realm and ports.

## Edit here

- Change local roles or client mappers in `realm-export.json`, and coordinate the API role mapping and [BFF capability mapping](../../web.bff.Server/Auth/README.md).
- For preview-specific URL changes, update the generation in `scripts/preview.mjs` and Compose interpolation together; see [environment](../../docs/environment.md).

## Rules

- Preserve consistent public issuer, internal backchannel, API audience, redirect URIs, web origins and logout URI. Do not replace the issuer with the Docker DNS address or allow wildcard redirects.
- Keep credentials as environment placeholders, not committed values; demo users are local only. Do not treat the realm as a production IdP configuration.
- Keycloak imports a realm only when it does not already exist. Plan explicit updates for persisted realms rather than expecting a new JSON export to overwrite them. Per-checkout realm names and BFF cookie names reduce collisions; simultaneous IdP sessions on the same hostname still need validation.
