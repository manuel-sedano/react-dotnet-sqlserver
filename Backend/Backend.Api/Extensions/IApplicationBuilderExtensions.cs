using Backend.Api.Middleware;
using Microsoft.AspNetCore.Builder;

namespace Backend.Api.Extensions;

/// <summary>
/// Extension methods for IApplicationBuilder to configure response wrapping middleware.
/// </summary>
public static class IApplicationBuilderExtensions
{
    /// <summary>
    /// Registers the ResponseWrappingMiddleware in the application pipeline.
    /// 
    /// Position in Pipeline (CRITICAL):
    /// 1. Exception Handler Middleware (global error handling)
    /// 2. CorrelationId Middleware (traceability)
    /// 3. AUTHENTICATION/AUTHORIZATION Middleware (security)
    /// 4. **ResponseWrapping Middleware** ← Register here
    /// 5. CORS, Routing, Endpoints
    /// 
    /// Why this position?
    /// - Must be AFTER exception handler: to not wrap error responses
    /// - Must be AFTER CorrelationId: to extract correlation ID
    /// - Must be AFTER auth: to handle secure endpoints correctly
    /// - Must be BEFORE endpoint handlers: to wrap successful responses
    /// 
    /// Usage in Program.cs:
    /// <code>
    /// var app = builder.Build();
    /// 
    /// // Exception handling (must be first)
    /// app.UseMiddleware&lt;GlobalExceptionHandlerMiddleware&gt;();
    /// 
    /// // Traceability
    /// app.UseMiddleware&lt;CorrelationIdMiddleware&gt;();
    /// 
    /// // Authentication/Authorization
    /// app.UseAuthentication();
    /// app.UseAuthorization();
    /// 
    /// // Response wrapping (must be here, before endpoints)
    /// app.UseResponseWrapping();
    /// 
    /// // Request logging
    /// app.UseMiddleware&lt;RequestLoggingMiddleware&gt;();
    /// 
    /// // Swagger
    /// if (app.Environment.IsDevelopment())
    /// {
    ///     app.UseSwagger();
    ///     app.UseSwaggerUI();
    /// }
    /// 
    /// // Routing and Endpoints
    /// app.UseRouting();
    /// app.MapControllers();
    /// </code>
    /// 
    /// </summary>
    /// <param name="app">The IApplicationBuilder instance.</param>
    /// <returns>The IApplicationBuilder for method chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown if app is null.</exception>
    public static IApplicationBuilder UseResponseWrapping(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        return app.UseMiddleware<ResponseWrappingMiddleware>();
    }
}
