namespace Backend.Application.Common.Responses;

/// <summary>Generic response envelope for all successful API responses.</summary>
/// <typeparam name=\"T\">The type of the response data.</typeparam>
public class ApiResponse<T>
{
    /// <summary>The actual response data (payload).</summary>
    public T? Data { get; init; }

    /// <summary>Metadata about the response (traceId, count, pagination, etc.).</summary>
    public IApiMeta? Meta { get; init; }

    /// <summary>Errors (null for successful responses per RFC7807 separation).</summary>
    public object? Errors { get; init; }
}
