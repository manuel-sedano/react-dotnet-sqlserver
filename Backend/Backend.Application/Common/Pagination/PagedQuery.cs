namespace Backend.Application.Common.Pagination;

using MediatR;
using Backend.Application.Common.Interfaces;

/// <summary>
/// Abstract base class for paginated queries implementing the CQRS pattern with MediatR.
/// 
/// OVERVIEW:
/// This class centralizes pagination logic to eliminate duplication across all modules.
/// Instead of declaring Page and Limit properties in every paginated query, queries
/// inherit them from this base class. This follows the DRY (Don't Repeat Yourself) principle
/// and ensures consistent pagination behavior across the application.
/// 
/// INHERITANCE PATTERN:
/// All paginated queries must inherit from PagedQuery{TResponse}:
/// <code>
/// public sealed class GetAllCustomerQuery : PagedQuery{CustomerPagedResponseDto}
/// {
///     public string? Name { get; init; }  // Filter-specific properties only
///     public int? StatusId { get; init; }
/// }
/// </code>
/// 
/// VALIDATION:
/// Pagination validation rules are centralized in PagedQueryValidator{T}.
/// Specific queries inherit these rules automatically without redeclaration.
/// Example: GetAllCustomerQueryValidator : PagedQueryValidator{GetAllCustomerQuery}
/// 
/// RESPONSE STRUCTURE:
/// The handler should return a paginated response with Data, Page, Limit, Total at root level.
/// The ResponseWrappingMiddleware automatically detects and envelopes these responses.
/// 
/// DEFAULT VALUES:
/// - Page: 1 (first page, 1-based indexing)
/// - Limit: 10 (items per page)
/// 
/// CONSTRAINTS (validated by PagedQueryValidator{T}):
/// - Page must be >= 1
/// - Limit must be between 1 and 100 (inclusive)
/// 
/// ERROR HANDLING:
/// When invalid values are provided (e.g., page=0, limit=101):
/// 1. MediatR validation behavior executes
/// 2. PagedQueryValidator{T} rules trigger ValidationException
/// 3. Global middleware catches exception and returns 400 ProblemDetails
/// 4. Client receives standard error response with validation details
/// 
/// ARCHITECTURE SCOPE:
/// This class is part of the centralized pagination infrastructure in
/// Backend.Application/Common/Pagination/. Use this base class for:
/// - User module, Customer module, Product module, etc.
/// - Any endpoint that requires server-side pagination
/// - Combo endpoints (use non-paginated approaches for small datasets)
/// 
/// BENEFITS:
/// 1. DRY - Pagination logic declared once, reused everywhere
/// 2. Consistency - All paginated endpoints behave uniformly
/// 3. Maintainability - Change pagination rules in one place
/// 4. Scalability - New modules can implement pagination in minutes
/// 5. SOLID - Follows Single Responsibility and Liskov Substitution principles
/// 
/// DOCUMENTATION:
/// See PAGINATION_IMPLEMENTATION_GUIDE.md in this folder for step-by-step examples.
/// </summary>
/// <typeparam name="TResponse">The type of response returned by the handler. 
/// Should be a paginated response DTO with Data, Page, Limit, Total properties at root level.</typeparam>
public abstract class PagedQuery<TResponse> : IRequest<TResponse>, IPagedRequest
{
    /// <summary>
    /// Gets the current page number (1-based indexing).
    /// 
    /// DEFAULT VALUE: 1 (first page)
    /// VALID RANGE: >= 1 (validated by PagedQueryValidator{T})
    /// 
    /// VALIDATION FLOW:
    /// - Query object created with Page value
    /// - MediatR pipeline executes validation behavior
    /// - PagedQueryValidator{T} checks: Page >= 1
    /// - If invalid: ValidationException thrown
    /// - Middleware catches and returns 400 ProblemDetails
    /// 
    /// USAGE EXAMPLE:
    /// Client sends: GET /api/v1/customer?page=2&limit=10
    /// Query object created: new GetAllCustomerQuery { Page = 2, Limit = 10, ... }
    /// Validation passes: Page = 2 is >= 1
    /// Handler executes with query object
    /// 
    /// CLIENT ERROR EXAMPLE:
    /// Client sends: GET /api/v1/customer?page=0&limit=10
    /// Query object created: new GetAllCustomerQuery { Page = 0, Limit = 10, ... }
    /// Validation fails: Page = 0 is not >= 1
    /// Exception thrown: ValidationException
    /// Response: 400 Bad Request with ProblemDetails
    /// </summary>
    public int Page { get; init; } = 1;

    /// <summary>
    /// Gets the maximum number of items per page (page size).
    /// 
    /// DEFAULT VALUE: 10 items per page
    /// VALID RANGE: 1 to 100 (inclusive, validated by PagedQueryValidator{T})
    /// MAXIMUM CONSTRAINT: 100 items per page
    /// 
    /// RATIONALE FOR MAXIMUM:
    /// - Prevents excessive memory consumption from large result sets
    /// - Protects database from heavy queries with millions of rows
    /// - Encourages frontend pagination UX patterns
    /// - Prevents DOS attacks via large page size requests
    /// - Can be changed globally in PagedQueryValidator{T} without updating individual queries
    /// 
    /// VALIDATION FLOW:
    /// - Query object created with Limit value
    /// - MediatR pipeline executes validation behavior
    /// - PagedQueryValidator{T} checks: 1 <= Limit <= 100
    /// - If invalid: ValidationException thrown
    /// - Middleware catches and returns 400 ProblemDetails
    /// 
    /// USAGE EXAMPLE:
    /// Valid: GET /api/v1/customer?page=1&limit=50  → Returns 50 items
    /// Valid: GET /api/v1/customer?limit=1           → Returns 1 item per page
    /// Invalid: GET /api/v1/customer?limit=0         → 400 error (must be >= 1)
    /// Invalid: GET /api/v1/customer?limit=101       → 400 error (must be <= 100)
    /// 
    /// CALCULATION:
    /// Total pages = (Total records + Limit - 1) / Limit
    /// Example: 255 records with Limit=10 = (255 + 10 - 1) / 10 = 26.4 → 27 pages
    /// </summary>
    public int Limit { get; init; } = 10;
}
