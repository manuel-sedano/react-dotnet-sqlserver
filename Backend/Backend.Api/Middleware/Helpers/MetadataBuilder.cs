using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Backend.Application.Common.Responses;

namespace Backend.Api.Middleware.Helpers;

/// <summary>
/// Helper class for building appropriate IApiMeta implementations based on response data.
/// Detects the response type and creates the correct metadata object.
/// </summary>
internal sealed class MetadataBuilder
{
    private MetadataBuilder() { }
    /// <summary>
    /// Builds appropriate metadata based on the response data type and HTTP status code.
    /// </summary>
    /// <param name="data">The response data.</param>
    /// <param name="traceId">The correlation ID / trace ID.</param>
    /// <param name="statusCode">The HTTP status code.</param>
    /// <returns>An IApiMeta implementation appropriate for the data type.</returns>
    internal static IApiMeta BuildMeta(object? data, string traceId, int statusCode)
    {
        if (data is null)
        {
            return new OperationMeta { Operation = GetOperationFromStatusCode(statusCode), TraceId = traceId };
        }

        // Check for paginated result
        var paginatedMeta = TryBuildPaginationMeta(data, traceId);
        if (paginatedMeta is not null)
        {
            return paginatedMeta;
        }

        // Check for collection
        if (IsEnumerable(data))
        {
            var count = GetCollectionCount(data);
            return new CountMeta { Count = count, TraceId = traceId };
        }

        // Check for operation result (created/updated/deleted)
        var operationMeta = TryBuildOperationMeta(data, traceId);
        if (operationMeta is not null)
        {
            return operationMeta;
        }

        // Default: simple object with operation metadata if it's a write operation
        var operation = GetOperationFromStatusCode(statusCode);
        return new OperationMeta { Operation = operation, TraceId = traceId };
    }

    /// <summary>
    /// Attempts to build PaginationMeta if the data matches pagination pattern.
    /// Looks for properties: data (array), page, limit, total.
    /// </summary>
    private static PaginationMeta? TryBuildPaginationMeta(object data, string traceId)
    {
        var dataType = data.GetType();
        var properties = dataType.GetProperties(BindingFlags.IgnoreCase | BindingFlags.Public);

        var dataProperty = properties.FirstOrDefault(p => p.Name.Equals("data", StringComparison.OrdinalIgnoreCase));
        var pageProperty = properties.FirstOrDefault(p => p.Name.Equals("page", StringComparison.OrdinalIgnoreCase));
        var limitProperty = properties.FirstOrDefault(p => p.Name.Equals("limit", StringComparison.OrdinalIgnoreCase));
        var totalProperty = properties.FirstOrDefault(p => p.Name.Equals("total", StringComparison.OrdinalIgnoreCase));

        // All pagination properties must exist
        if (dataProperty is null || pageProperty is null || limitProperty is null || totalProperty is null)
        {
            return null;
        }

        var dataValue = dataProperty.GetValue(data);
        var pageValue = pageProperty.GetValue(data);
        var limitValue = limitProperty.GetValue(data);
        var totalValue = totalProperty.GetValue(data);

        if (dataValue is not IEnumerable || pageValue is not int || limitValue is not int || totalValue is not int)
        {
            return null;
        }

        // Note: traceId parameter is used implicitly in the return statement below

        return new PaginationMeta
        {
            Page = (int)pageValue,
            Limit = (int)limitValue,
            Total = (int)totalValue,
            TraceId = traceId
        };
    }

    /// <summary>
    /// Attempts to build OperationMeta if the data has an operation property.
    /// </summary>
    private static OperationMeta? TryBuildOperationMeta(object data, string traceId)
    {
        var dataType = data.GetType();
        var operationProperty = dataType.GetProperty("operation", BindingFlags.IgnoreCase | BindingFlags.Public);

        if (operationProperty is null)
        {
            return null;
        }

        var operationValue = operationProperty.GetValue(data) as string;
        if (operationValue is null)
        {
            return null;
        }

        return new OperationMeta
        {
            Operation = operationValue.ToLowerInvariant(),
            TraceId = traceId
        };
    }

    /// <summary>
    /// Determines if an object is enumerable (collection) but not string.
    /// </summary>
    private static bool IsEnumerable(object? data)
    {
        if (data is null)
        {
            return false;
        }

        if (data is string)
        {
            return false;
        }

        return data is IEnumerable;
    }

    /// <summary>
    /// Gets the count of items in a collection.
    /// </summary>
    private static int GetCollectionCount(object data)
    {
        if (data is ICollection collection)
        {
            return collection.Count;
        }

        if (data is IEnumerable enumerable)
        {
            return enumerable.Cast<object>().Count();
        }

        return 0;
    }

    /// <summary>
    /// Maps HTTP status code to operation type.
    /// </summary>
    private static string GetOperationFromStatusCode(int statusCode)
    {
        return statusCode switch
        {
            201 => ResponseWrappingConstants.Operations.Created,
            204 => ResponseWrappingConstants.Operations.Deleted,
            _ => string.Empty
        };
    }
}
