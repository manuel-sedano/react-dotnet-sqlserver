namespace Backend.Application.Common.Responses;

/// <summary>Metadata for CRUD operation responses indicating the operation performed.</summary>
public class OperationMeta : IApiMeta
{
    /// <summary>The operation performed: 'created', 'updated', 'deleted'.</summary>
    public string Operation { get; init; } = string.Empty;

    /// <summary>Correlation ID for end-to-end tracing.</summary>
    public string TraceId { get; init; } = string.Empty;
}
