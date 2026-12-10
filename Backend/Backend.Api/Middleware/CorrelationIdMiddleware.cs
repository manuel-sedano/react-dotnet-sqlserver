using Backend.Api.Constants;
using Serilog.Context;

namespace Backend.Api.Middleware;

public sealed class CorrelationIdMiddleware
{
    private readonly RequestDelegate _next;

    public CorrelationIdMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = Guid.TryParse(context.Request.Headers[ApiConstants.Headers.CorrelationId].FirstOrDefault(), out var id)
            ? id.ToString() : Guid.NewGuid().ToString();

        context.Items[ApiConstants.ContextItems.CorrelationId] = correlationId;
        context.Response.Headers[ApiConstants.Headers.CorrelationId] = correlationId;

        using (LogContext.PushProperty("CorrelationId", correlationId))
        using (LogContext.PushProperty("RequestPath", context.Request.Path.Value))
        using (LogContext.PushProperty("RequestMethod", context.Request.Method))
        {
            await _next(context);
        }
    }
}
