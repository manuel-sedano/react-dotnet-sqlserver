---
name: ypf-http-security-headers
description: Review HTTP response security headers for YPF web applications, preserving secure defaults and documenting environment exceptions.
---
# HTTP security headers

Source: supplied Lineamientos - Seguridad, pages 4–5, HTTP header configuration for YPF sites. The source describes IIS/web.config; adapt the equivalent behavior to ASP.NET Core and review with corporate security.

- Suppress unnecessary technology disclosure (`X-Powered-By`, server banners). Review frame policy (`X-Frame-Options` and CSP `frame-ancestors`), HSTS for HTTPS deployments and `X-Content-Type-Options: nosniff`.
- Preserve stricter existing protections. The source also lists legacy X-XSS-Protection; do not rely on it instead of CSP/output encoding, and confirm current corporate browser policy before changing it.
- Review BFF and API middleware and actual responses, including error responses. Never allow arbitrary embedding or disable HTTPS just to make a development preview work. Document differences between loopback development and production.
