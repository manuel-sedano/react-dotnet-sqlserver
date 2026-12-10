# ASP.NET Core BFF and proxy

## Already implemented

- `Program.cs` serves the compiled React SPA from `wwwroot`, provides static files and history fallback, maps `/health` to a SQL cache probe and registers the internal API HTTP client. Reserved API/auth paths do not fall back to HTML.
- `Controllers/ApiProxyController.cs` forwards authenticated JSON requests under `/bff/api/{**path}` to the configured internal API. The versioned path regex, fixed destination, 1 MiB body limit, query forwarding, safe methods and CSRF checks are centralized. It sends server-side Bearer, `CorrelationId` and `ApplicationId`, and only forwards supported JSON and safe internal Location responses.
- `Program.cs` also configures CSP, frame denial, no-sniff and referrer policy. Read [Auth](Auth/README.md) for sessions and permission mapping.

## Edit here

- Add new business endpoints in the [API](../Backend/Backend.Api/README.md); the BFF already forwards compatible versioned paths. Do not create one proxy controller per module.
- Change `ApiProxyController.cs` only to extend a deliberately reviewed shared proxy contract, for example a separately authorized upload endpoint. Current forwarding is JSON, not a generic file or arbitrary HTTP proxy.
- Use `Program.cs` for shared HTTP/security configuration, and [environment settings](../docs/environment.md) for internal API and certificate settings.

## Rules

- Never accept a destination URL from the browser. Preserve the versioned path allowlist, authentication, CSRF on mutations, safe headers and request limits. Do not forward client Cookie, arbitrary Authorization or upstream Set-Cookie headers.
- Do not expose access/refresh tokens; only the BFF sends the access token to the API. Keep SQL/API host ports private.
- Preserve HTTPS and anti-framing protections. The Coding Platform iframe cannot currently render this protected application; use a top-level browser for local preview. Do not remove `X-Frame-Options: DENY` or `frame-ancestors 'none'` to make it appear embedded.
- Keep configuration local/production distinct. The checked-in Compose is a local development stack, not corporate deployment infrastructure.
