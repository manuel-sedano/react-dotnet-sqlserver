using Backend.Api.Middleware;

namespace Backend.Api.Extensions
{

    public static class MiddlewareExtensions
    {
        public static WebApplication UseCustomMiddlewares(
            this WebApplication app)
        {

            // ── Middleware pipeline ───────────────────────────────────────────────────────
            // Order matters. Rule: outer middleware = broader scope, inner = narrower.
            //
            //  1. GlobalExceptionHandlerMiddleware  — catches ALL unhandled exceptions (outermost)
            //  2. CorrelationIdMiddleware           — injects CorrelationId into LogContext for ALL subsequent logs
            //  3. UseSerilogRequestLogging          — one structured line per request; enriched with authenticated UserId
            //  4. RequestLoggingMiddleware          — pushes additional per-request ambient properties (IP, etc.)
            //  5. UseHttpsRedirection
            //  6. UseAuthentication / UseAuthorization
            //  7. ResponseWrappingMiddleware        — standardizes all successful responses (must be BEFORE MapControllers)
            //  8. MapControllers
            app.UseMiddleware<GlobalExceptionHandlerMiddleware>();
            app.UseResponseWrapping();
            app.UseMiddleware<RequestLoggingMiddleware>();


            return app;
        }
    }

}