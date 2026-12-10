using System.Text.Json;
using Backend.Application.Common.Responses;

namespace Backend.Api.Middleware.Helpers;

/// <summary>
/// Validates and filters which HTTP responses should be excluded from wrapping.
/// 
/// Excludes:
/// - Swagger/OpenAPI endpoints
/// - File downloads (Content-Disposition header)
/// - Streams and Server-Sent Events
/// - Binary/media content types
/// - RFC7807 error responses
/// - Already wrapped responses (ApiResponse{T})
/// - 204 No Content, 304 Not Modified status codes
/// - Empty response bodies
/// </summary>
internal sealed class ExclusionFilter
{
    private ExclusionFilter() { }
    /// <summary>
    /// Determines if the response should be excluded from wrapping based on status code, content type, and path.
    /// </summary>
    public static bool ShouldExclude(HttpContext context)
    {
        // Check status code
        if (ResponseWrappingConstants.StatusCodesToIgnore.NoContent == context.Response.StatusCode ||
            ResponseWrappingConstants.StatusCodesToIgnore.NotModified == context.Response.StatusCode)
        {
            return true;
        }

        // Only wrap successful responses (200, 201, 202)
        if (context.Response.StatusCode != 200 && 
            context.Response.StatusCode != 201 && 
            context.Response.StatusCode != 202)
        {
            return true;
        }

        // Check Content-Type
        var contentType = context.Response.ContentType;
        if (ResponseWrappingConstants.MimeTypesToExclude.ShouldExclude(contentType))
        {
            return true;
        }

        // Check for file download (Content-Disposition header)
        if (context.Response.Headers.TryGetValue("Content-Disposition", out var disposition) &&
            !string.IsNullOrEmpty(disposition.ToString()))
        {
            return true;
        }

        // Check if Swagger/OpenAPI endpoint
        var path = context.Request.Path.Value ?? string.Empty;
        if (IsSwaggerEndpoint(path))
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Determines if the response body is a RFC7807 error response (ProblemDetails).
    /// </summary>
    public static bool IsRfc7807Error(HttpContext context, string? bodyJson)
    {
        if (string.IsNullOrWhiteSpace(bodyJson))
        {
            return false;
        }

        // RFC7807 error responses have specific structure: type, title, status fields
        try
        {
            var element = JsonDocument.Parse(bodyJson).RootElement;

            // Check for RFC7807 required or common fields
            var hasType = element.TryGetProperty("type", out _);
            var hasTitle = element.TryGetProperty("title", out _);
            var hasStatus = element.TryGetProperty("status", out _);

            // If it has type, title AND status, it's likely RFC7807 format
            return hasType && hasTitle && hasStatus;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Determines if the response body is already wrapped in ApiResponse{T} structure.
    /// </summary>
    public static bool IsAlreadyWrapped(string? bodyJson)
    {
        if (string.IsNullOrWhiteSpace(bodyJson))
        {
            return false;
        }

        try
        {
            var element = JsonDocument.Parse(bodyJson).RootElement;

            // ApiResponse{T} has: data, meta, errors
            var hasData = element.TryGetProperty(ResponseWrappingConstants.EnvelopeProperties.Data, out _);
            var hasMeta = element.TryGetProperty(ResponseWrappingConstants.EnvelopeProperties.Meta, out _);
            var hasErrors = element.TryGetProperty(ResponseWrappingConstants.EnvelopeProperties.Errors, out _);

            // If response has all three envelope properties, it's likely already wrapped
            return hasData && hasMeta && hasErrors;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Checks if the request path is a Swagger/OpenAPI endpoint.
    /// </summary>
    private static bool IsSwaggerEndpoint(string path)
    {
        return path.Contains("/swagger", StringComparison.OrdinalIgnoreCase) ||
               path.Contains("/openapi", StringComparison.OrdinalIgnoreCase);
    }
}
