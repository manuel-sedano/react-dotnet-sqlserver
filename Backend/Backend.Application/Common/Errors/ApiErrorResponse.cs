namespace Backend.Application.Common.Errors;

/// <summary>
/// Standard ProblemDetails-based error response returned to clients for every API error.
/// All error paths (4xx, 5xx) must use this shape.
/// </summary>
public class ApiErrorResponse
{
    /// <summary>URI identifying the error category (validation, conflict, not-found, etc.).</summary>
    public string Type { get; init; } = string.Empty;

    /// <summary>Human-readable error category title.</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>HTTP status code.</summary>
    public int Status { get; init; }

    /// <summary>
    /// Array of individual error messages.
    /// Each entry carries a numeric domain code, user-facing message, optional field, and severity.
    /// </summary>
    public IReadOnlyList<ApiErrorMessage> Messages { get; init; } = [];

    /// <summary>Optional additional context (e.g. inner exception in development).</summary>
    public string? Detail { get; init; }

    /// <summary>Request path that triggered the error.</summary>
    public string Instance { get; init; } = string.Empty;

    /// <summary>Unique identifier for tracing this error across logs.</summary>
    public string CorrelationId { get; init; } = string.Empty;

    /// <summary>ISO 8601 timestamp of when the error occurred.</summary>
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
}
