using System.Text.Json;
using Backend.Application.Common.Responses;

namespace Backend.Api.Middleware.Helpers;

/// <summary>
/// Detects the type of response (simple object, collection, or paginated result)
/// to apply the appropriate metadata wrapper.
/// </summary>
public sealed class ResponseTypeDetector
{
    /// <summary>Detects the response type from a JSON element.</summary>
    public static ResponseWrappingConstants.ResponseType Detect(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.Array => ResponseWrappingConstants.ResponseType.Collection,
            JsonValueKind.Object => DetectObjectType(element),
            _ => ResponseWrappingConstants.ResponseType.Unknown
        };
    }

    private static ResponseWrappingConstants.ResponseType DetectObjectType(JsonElement obj)
    {
        // Check if it's a paginated response
        // Must have: data (array), page, limit, total
        if (IsPaginatedResponse(obj))
        {
            return ResponseWrappingConstants.ResponseType.Paginated;
        }

        // Otherwise, it's a simple object
        return ResponseWrappingConstants.ResponseType.Simple;
    }

    private static bool IsPaginatedResponse(JsonElement obj)
    {
        // A paginated response must have:
        // - "data" property (typically an array)
        // - "page" property (integer)
        // - "limit" property (integer)
        // - "total" property (integer)

        var hasData = obj.TryGetProperty(
            ResponseWrappingConstants.EnvelopeProperties.Data,
            out var dataElement);
        
        if (!hasData)
            return false;

        var hasPage = obj.TryGetProperty(
            ResponseWrappingConstants.EnvelopeProperties.Page,
            out var pageElement) 
            && pageElement.ValueKind == JsonValueKind.Number;

        var hasLimit = obj.TryGetProperty(
            ResponseWrappingConstants.EnvelopeProperties.Limit,
            out var limitElement) 
            && limitElement.ValueKind == JsonValueKind.Number;

        var hasTotal = obj.TryGetProperty(
            ResponseWrappingConstants.EnvelopeProperties.Total,
            out var totalElement) 
            && totalElement.ValueKind == JsonValueKind.Number;

        // All required fields must be present
        return hasPage && hasLimit && hasTotal;
    }
}
