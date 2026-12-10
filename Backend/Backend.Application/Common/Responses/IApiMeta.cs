namespace Backend.Application.Common.Responses;

/// <summary>Base interface for API response metadata with traceId.</summary>
public interface IApiMeta
{
    /// <summary>Correlation ID for end-to-end tracing.</summary>
    string TraceId { get; init; }
}
