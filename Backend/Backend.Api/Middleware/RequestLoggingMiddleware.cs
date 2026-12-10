using Serilog.Context;

namespace Backend.Api.Middleware;

/// <summary>
/// Pushes per-request ambient properties into Serilog's <see cref="Serilog.Context.LogContext"/>
/// so that every log entry emitted during the request automatically carries them.
///
/// <para><b>Properties added here:</b></para>
/// <list type="bullet">
///   <item>
///     <term>ClientIp</term>
///     <description>Remote IP address of the caller (available immediately, before authentication).</description>
///   </item>
/// </list>
///
/// <para><b>Properties NOT added here (handled elsewhere):</b></para>
/// <list type="bullet">
///   <item>
///     <term>CorrelationId / RequestPath / RequestMethod</term>
///     <description>Pushed by <see cref="CorrelationIdMiddleware"/>, which runs before this middleware.</description>
///   </item>
///   <item>
///     <term>UserId / UserName</term>
///     <description>
///       Resolved in <c>app.UseSerilogRequestLogging(EnrichDiagnosticContext)</c> at
///       response-completion time — after <c>UseAuthentication</c> has populated
///       <c>HttpContext.User</c>. Pushing UserId here would always yield "anonymous"
///       because authentication middleware runs later in the pipeline.
///     </description>
///   </item>
/// </list>
/// </summary>
public sealed class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;

    public RequestLoggingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var clientIp = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        using (LogContext.PushProperty("ClientIp", clientIp))
        {
            await _next(context);
        }
    }
}
