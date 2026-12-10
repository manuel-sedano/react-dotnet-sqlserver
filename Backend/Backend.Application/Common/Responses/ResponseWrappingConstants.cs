namespace Backend.Application.Common.Responses;

/// <summary>
/// Centralized constants for response wrapping to eliminate magic strings.
/// Ensures consistency across the middleware and helpers.
/// </summary>
public static class ResponseWrappingConstants
{
    /// <summary>MIME types that should NOT be wrapped.</summary>
    public static class MimeTypesToExclude
    {
        public const string ApplicationOctetStream = "application/octet-stream";
        public const string ApplicationPdf = "application/pdf";
        public const string TextEventStream = "text/event-stream";
        public const string ApplicationSwaggerJson = "application/swagger+json";
        public const string ApplicationJson = "application/json";
        
        public static readonly string[] ImageTypes = { "image/", "video/", "audio/" };
        
        /// <summary>Check if MIME type should be excluded from wrapping.</summary>
        public static bool ShouldExclude(string? contentType)
        {
            if (string.IsNullOrEmpty(contentType))
                return false;
                
            return contentType.Contains(ApplicationOctetStream, StringComparison.OrdinalIgnoreCase) ||
                   contentType.Contains(ApplicationPdf, StringComparison.OrdinalIgnoreCase) ||
                   contentType.Contains(TextEventStream, StringComparison.OrdinalIgnoreCase) ||
                   contentType.Contains("problem+json", StringComparison.OrdinalIgnoreCase) ||
                   ImageTypes.Any(t => contentType.Contains(t, StringComparison.OrdinalIgnoreCase));
        }
    }

    /// <summary>HTTP status codes that should NOT be wrapped.</summary>
    public static class StatusCodesToIgnore
    {
        public const int NoContent = 204;
        public const int NotModified = 304;
    }

    /// <summary>CRUD operation names for OperationMeta.</summary>
    public static class Operations
    {
        public const string Created = "created";
        public const string Updated = "updated";
        public const string Deleted = "deleted";
    }

    /// <summary>Response envelope property names.</summary>
    public static class EnvelopeProperties
    {
        public const string Data = "data";
        public const string Meta = "meta";
        public const string Errors = "errors";
        public const string TraceId = "traceId";
        public const string Count = "count";
        public const string Page = "page";
        public const string Limit = "limit";
        public const string Total = "total";
        public const string TotalPages = "totalPages";
        public const string Operation = "operation";
    }

    /// <summary>Response types detected by ResponseTypeDetector.</summary>
    public enum ResponseType
    {
        Unknown = 0,
        Simple = 1,
        Collection = 2,
        Paginated = 3
    }
}
