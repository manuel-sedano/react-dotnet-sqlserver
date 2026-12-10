namespace Backend.Application.Common.Pagination;

/// <summary>
/// Generic base class for paginated API responses.
/// 
/// Provides a standardized structure for all paginated endpoints across the application.
/// This ensures consistency in response format and enables the ResponseWrappingMiddleware
/// to properly detect and envelope paginated responses.
/// 
/// The Data, Page, Limit, and Total properties must be at the root level for the middleware
/// to correctly identify this as a paginated response and calculate TotalPages.
/// </summary>
/// <typeparam name="T">The type of items in the paginated collection.</typeparam>
public sealed class PaginatedResponse<T>
{
    /// <summary>
    /// Gets the collection of items for the current page.
    /// </summary>
    public IReadOnlyCollection<T> Data { get; init; } = new List<T>();

    /// <summary>
    /// Gets the current page number (1-based).
    /// Must be >= 1. Validated by PagedQueryValidator.
    /// </summary>
    public int Page { get; init; }

    /// <summary>
    /// Gets the maximum number of items per page.
    /// Must be between 1 and 100. Validated by PagedQueryValidator.
    /// </summary>
    public int Limit { get; init; }

    /// <summary>
    /// Gets the total number of items across all pages.
    /// Calculated from database query results.
    /// </summary>
    public int Total { get; init; }

    /// <summary>
    /// Gets the total number of pages.
    /// Calculated as: (Total + Limit - 1) / Limit
    /// </summary>
    public int TotalPages => (Total + Limit - 1) / Limit;
}
