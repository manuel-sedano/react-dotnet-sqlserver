namespace Backend.Application.Common.Responses;

/// <summary>Metadata for simple collection responses containing item count.</summary>
public class CountMeta : IApiMeta
{
    /// <summary>Total number of items in the collection.</summary>
    public int Count { get; init; }

    /// <summary>Correlation ID for end-to-end tracing.</summary>
    public string TraceId { get; init; } = string.Empty;
}
