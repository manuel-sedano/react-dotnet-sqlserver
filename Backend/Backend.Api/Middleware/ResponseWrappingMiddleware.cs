using System.Text.Json;
using Backend.Api.Constants;
using Backend.Api.Middleware.Helpers;
using Backend.Application.Common.Responses;

namespace Backend.Api.Middleware;

/// <summary>
/// Middleware that automatically wraps successful HTTP responses in a standardized ApiResponse{T} envelope.
/// 
/// Behavior:
/// - Intercepts responses with status codes 200, 201, 202
/// - Detects response type: simple object, collection, or paginated result
/// - Wraps with appropriate metadata (traceId, count, pagination, operation)
/// - Propagates CorrelationId from the request context
/// 
/// Exclusions (NOT wrapped):
/// - RFC7807 error responses (ApiErrorResponse)
/// - 204 No Content, 304 Not Modified
/// - Swagger/OpenAPI endpoints
/// - File downloads, streams, Server-Sent Events
/// - Responses with MIME types: binary, images, video, audio, SSE
/// 
/// Order in pipeline: AFTER GlobalExceptionHandler, BEFORE MapControllers
/// </summary>
public sealed class ResponseWrappingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly JsonSerializerOptions _jsonOptions;

    public ResponseWrappingMiddleware(RequestDelegate next)
    {
        _next = next ?? throw new ArgumentNullException(nameof(next));

        // Configure System.Text.Json with camelCase naming and null handling
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
            WriteIndented = false
        };
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Store original response body stream
        var originalBodyStream = context.Response.Body;

        try
        {
            // Replace response body with a buffered stream so we can read and modify it
            using var bufferedStream = new MemoryStream();
            context.Response.Body = bufferedStream;

            // Continue the pipeline
            await _next(context);

            // After the response is generated, potentially wrap it
            await WrapResponseIfNeededAsync(context, originalBodyStream);
        }
        finally
        {
            // Restore the original body stream
            context.Response.Body = originalBodyStream;
        }
    }

    private async Task WrapResponseIfNeededAsync(HttpContext context, Stream originalBodyStream)
    {
        // Check if this response should be excluded from wrapping
        if (ExclusionFilter.ShouldExclude(context))
        {
            // Copy buffered body directly to original stream without wrapping
            var bufferedStream = context.Response.Body;
            if (bufferedStream is MemoryStream ms)
            {
                ms.Seek(0, SeekOrigin.Begin);
                await ms.CopyToAsync(originalBodyStream);
            }
            return;
        }

        // Read the buffered response body
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        using var reader = new StreamReader(context.Response.Body);
        var bodyJson = await reader.ReadToEndAsync();

        // Check for RFC7807 error responses and double-wrapping
        if (ExclusionFilter.IsRfc7807Error(context, bodyJson) || 
            ExclusionFilter.IsAlreadyWrapped(bodyJson))
        {
            // Write original body directly
            context.Response.Body.Seek(0, SeekOrigin.Begin);
            await context.Response.Body.CopyToAsync(originalBodyStream);
            return;
        }

        // Get CorrelationId from context
        var correlationId = context.Items[ApiConstants.ContextItems.CorrelationId]?.ToString()
                          ?? context.TraceIdentifier
                          ?? Guid.NewGuid().ToString();

        // Wrap the response
        var enveloper = new ResponseEnveloper(correlationId, _jsonOptions);
        var wrappedJson = enveloper.WrapResponse(bodyJson, context.Response.StatusCode);

        // Write wrapped response to original stream
        var wrappedBytes = System.Text.Encoding.UTF8.GetBytes(wrappedJson);
        await originalBodyStream.WriteAsync(wrappedBytes, 0, wrappedBytes.Length);
    }
}
