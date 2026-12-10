using System.Text.Json;
using Backend.Application.Common.Responses;

namespace Backend.Api.Middleware.Helpers;

/// <summary>
/// Envelopes HTTP response bodies in ApiResponse{T} with appropriate metadata.
/// 
/// Detects response type (simple, collection, paginated) and builds the corresponding
/// ApiResponse{T} with IApiMeta implementation (CountMeta, PaginationMeta, OperationMeta).
/// </summary>
internal sealed class ResponseEnveloper
{
    private readonly string _correlationId;
    private readonly JsonSerializerOptions _jsonOptions;

    public ResponseEnveloper(string correlationId, JsonSerializerOptions jsonOptions)
    {
        _correlationId = correlationId ?? Guid.NewGuid().ToString();
        _jsonOptions = jsonOptions ?? throw new ArgumentNullException(nameof(jsonOptions));
    }

    /// <summary>
    /// Wraps the response body in ApiResponse{T} with appropriate metadata based on status code and content.
    /// </summary>
    public string WrapResponse(string bodyJson, int statusCode)
    {
        // Empty body: wrap as null
        if (string.IsNullOrWhiteSpace(bodyJson))
        {
            return WrapEmptyResponse(statusCode);
        }

        // Try to deserialize to JsonElement for type detection
        var element = JsonDeserializationHelper.TryDeserializeToJsonElement(bodyJson);
        if (element == null)
        {
            // Invalid JSON: wrap as string
            return WrapAsStringResponse(bodyJson, statusCode);
        }

        // Detect response type and build appropriate envelope
        var responseType = ResponseTypeDetector.Detect(element.Value);

        return responseType switch
        {
            ResponseWrappingConstants.ResponseType.Collection => WrapCollectionResponse(element.Value),
            ResponseWrappingConstants.ResponseType.Paginated => WrapPaginatedResponse(element.Value),
            _ => WrapSimpleResponse(element.Value, statusCode)
        };
    }

    /// <summary>
    /// Wraps a simple object response (GET single, POST, PUT, PATCH, DELETE with body).
    /// </summary>
    private string WrapSimpleResponse(JsonElement data, int statusCode)
    {
        var meta = BuildMetadataForStatus(statusCode);

        var wrapper = new
        {
            data,
            meta,
            errors = (object?)null
        };

        return JsonSerializer.Serialize(wrapper, _jsonOptions);
    }

    /// <summary>
    /// Wraps a collection response (GET multiple items).
    /// Builds CountMeta with item count.
    /// </summary>
    private string WrapCollectionResponse(JsonElement data)
    {
        // Count items in array
        var count = data.GetArrayLength();

        var meta = new CountMeta
        {
            Count = count,
            TraceId = _correlationId
        };

        var wrapper = new
        {
            data,
            meta = new
            {
                meta.Count,
                TraceId = meta.TraceId
            },
            errors = (object?)null
        };

        return JsonSerializer.Serialize(wrapper, _jsonOptions);
    }

    /// <summary>
    /// Wraps a paginated response.
    /// Extracts page, limit, total and builds PaginationMeta with calculated totalPages.
    /// </summary>
    private string WrapPaginatedResponse(JsonElement obj)
    {
        // Extract pagination properties
        obj.TryGetProperty(ResponseWrappingConstants.EnvelopeProperties.Data, out var data);
        obj.TryGetProperty(ResponseWrappingConstants.EnvelopeProperties.Page, out var pageElement);
        obj.TryGetProperty(ResponseWrappingConstants.EnvelopeProperties.Limit, out var limitElement);
        obj.TryGetProperty(ResponseWrappingConstants.EnvelopeProperties.Total, out var totalElement);

        var page = pageElement.TryGetInt32(out var p) ? p : 1;
        var limit = limitElement.TryGetInt32(out var l) ? l : 20;
        var total = totalElement.TryGetInt32(out var t) ? t : 0;

        var meta = new PaginationMeta
        {
            Page = page,
            Limit = limit,
            Total = total,
            TraceId = _correlationId
        };

        var wrapper = new
        {
            data,
            meta = new
            {
                meta.Page,
                meta.Limit,
                meta.Total,
                meta.TotalPages,
                TraceId = meta.TraceId
            },
            errors = (object?)null
        };

        return JsonSerializer.Serialize(wrapper, _jsonOptions);
    }

    /// <summary>
    /// Wraps an empty response body (null/void).
    /// Used for DELETE without body or empty responses.
    /// </summary>
    private string WrapEmptyResponse(int statusCode)
    {
        var meta = BuildMetadataForStatus(statusCode);

        var wrapper = new
        {
            data = (object?)null,
            meta,
            errors = (object?)null
        };

        return JsonSerializer.Serialize(wrapper, _jsonOptions);
    }

    /// <summary>
    /// Wraps response that failed to deserialize as JSON (fallback to string).
    /// </summary>
    private string WrapAsStringResponse(string bodyContent, int statusCode)
    {
        var meta = BuildMetadataForStatus(statusCode);

        var wrapper = new
        {
            data = bodyContent,
            meta,
            errors = (object?)null
        };

        return JsonSerializer.Serialize(wrapper, _jsonOptions);
    }

    /// <summary>
    /// Builds the appropriate IApiMeta implementation based on HTTP status code.
    /// </summary>
    private object BuildMetadataForStatus(int statusCode)
    {
        return statusCode switch
        {
            201 => new
            {
                Operation = ResponseWrappingConstants.Operations.Created,
                TraceId = _correlationId
            },            
            200 or 202 => new
            {
                TraceId = _correlationId
            },
            _ => new
            {
                TraceId = _correlationId
            }
        };
    }

    
}
