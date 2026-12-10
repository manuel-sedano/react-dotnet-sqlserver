namespace Backend.Application.Common.Interfaces;

/// <summary>
/// Interface defining the contract for paginated requests.
/// Implementations should support page-based pagination with configurable page size.
/// </summary>
public interface IPagedRequest
{
    /// <summary>
    /// Gets the page number (1-based). Must be greater than or equal to 1.
    /// </summary>
    int Page { get; }

    /// <summary>
    /// Gets the maximum number of items per page. Must be between 1 and 100.
    /// </summary>
    int Limit { get; }
}
