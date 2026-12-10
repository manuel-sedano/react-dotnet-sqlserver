namespace Backend.Api.Middleware;

/// <summary>
/// Middleware that injects the mandatory YPF HTTP security headers into every response
/// and removes server-technology disclosure headers.
/// </summary>
public sealed class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;

    private const string XFrameOptionsValue = "SAMEORIGIN";
    private const string XXssProtectionValue = "1; mode=block";
    private const string XContentTypeOptionsValue = "nosniff";
    private const string ReferrerPolicyValue = "no-referrer-when-downgrade";
    private const string StrictTransportSecurityValue = "max-age=86400; includeSubDomains";
    private const string ContentSecurityPolicyValue = "default-src 'self' https: data:;";

    public SecurityHeadersMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        context.Response.OnStarting(() =>
        {
            var response = context.Response;

            response.Headers["X-Frame-Options"] = XFrameOptionsValue;
            response.Headers["X-XSS-Protection"] = XXssProtectionValue;
            response.Headers["X-Content-Type-Options"] = XContentTypeOptionsValue;
            response.Headers["Referrer-Policy"] = ReferrerPolicyValue;
            response.Headers["Strict-Transport-Security"] = StrictTransportSecurityValue;
            response.Headers["Content-Security-Policy"] = ContentSecurityPolicyValue;

            if (response.Headers.ContainsKey("X-Powered-By"))
            {
                response.Headers.Remove("X-Powered-By");
            }

            return Task.CompletedTask;
        });

        return _next(context);
    }
}
