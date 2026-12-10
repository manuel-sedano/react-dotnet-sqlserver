namespace Backend.Application.Common.Responses;

/// <summary>Metadata for paginated responses with pagination details.</summary>
public class PaginationMeta : IApiMeta
{
    /// <summary>Current page number (1-based).</summary>
    public int Page { get; init; }

    /// <summary>Items per page.</summary>
    public int Limit { get; init; }

    /// <summary>Total number of items across all pages.</summary>
    public int Total { get; init; }

    /// <summary>Calculated total number of pages.</summary>
    public int TotalPages => (Total + Limit - 1) / Limit;

    /// <summary>Correlation ID for end-to-end tracing.</summary>
    public string TraceId { get; init; } = string.Empty;
}
