using Backend.Api.Middleware;

namespace Backend.Api.Extensions;

/// <summary>
/// Extension methods for IServiceCollection to configure response wrapping services.
/// </summary>
public static class ResponseWrappingExtensions
{
    /// <summary>
    /// Registers response wrapping services in the dependency injection container.
    /// This method should be called during application startup in Program.cs
    /// before building the host.
    ///
    /// Usage:
    ///   services.AddResponseWrapping(options => { /* configure */ });
    /// </summary>
    /// <param name="services">The IServiceCollection to register services into.</param>
    /// <param name="configure">Optional configuration delegate for ResponseWrappingOptions.</param>
    /// <returns>The IServiceCollection for method chaining.</returns>
    public static IServiceCollection AddResponseWrapping(
        this IServiceCollection services,
        Action<ResponseWrappingOptions>? configure = null)
    {
        // Create and configure options
        var options = new ResponseWrappingOptions();
        configure?.Invoke(options);

        // Validate configuration
        options.Validate();

        // Register options for DI
        services.AddSingleton(options);

        return services;
    }

    /// <summary>
    /// Registers response wrapping middleware in the application pipeline.
    /// </summary>
    /// <param name="builder">The IApplicationBuilder to add middleware to.</param>
    /// <param name="configure">Optional configuration delegate for ResponseWrappingOptions.</param>
    /// <returns>The IApplicationBuilder for method chaining.</returns>
    public static IApplicationBuilder UseResponseWrapping(
        this IApplicationBuilder builder,
        Action<ResponseWrappingOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var options = new ResponseWrappingOptions();
        configure?.Invoke(options);

        // Validate configuration
        options.Validate();

        // Skip middleware if disabled
        if (!options.Enable)
            return builder;

        // Register middleware with resolved options
        return builder.UseMiddleware<ResponseWrappingMiddleware>(options);
    }
}

/// <summary>
/// Configuration options for ResponseWrappingMiddleware.
/// Controls behavior of the response standardization middleware.
/// </summary>
public sealed class ResponseWrappingOptions
{
    /// <summary>
    /// Enable or disable response wrapping globally.
    /// Default: true.
    /// When false, middleware is skipped entirely.
    /// </summary>
    public bool Enable { get; init; } = true;

    /// <summary>
    /// Enable wrapping only for successful responses (2xx status codes).
    /// Default: true.
    /// When false, all responses are evaluated for wrapping.
    /// Note: Error responses (RFC7807) are always ignored regardless of this setting.
    /// </summary>
    public bool EnableForSuccessfulResponses { get; init; } = true;

    /// <summary>
    /// Routes or paths to exclude from response wrapping.
    /// Example: ["/health", "/metrics", "/swagger/*"]
    /// Default: empty array (no exclusions).
    /// Supports wildcards in route patterns.
    /// </summary>
    public IReadOnlyList<string> ExcludeRoutes { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Enable detailed request/response logging for debugging the middleware behavior.
    /// Default: false.
    /// When true, logs body content, content type detection, and wrapping decisions.
    /// Only recommended for development; disable in production for performance.
    /// </summary>
    public bool LoggingEnabled { get; init; } = false;

    /// <summary>
    /// Validates the options configuration for correctness.
    /// Called automatically by extension methods; can also be called manually.
    /// </summary>
    /// <exception cref="ArgumentException">Thrown if configuration is invalid.</exception>
    public void Validate()
    {
        ArgumentNullException.ThrowIfNull(ExcludeRoutes);
    }
}
