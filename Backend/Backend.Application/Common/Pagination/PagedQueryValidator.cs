namespace Backend.Application.Common.Pagination;

using FluentValidation;
using Backend.Application.Common.Interfaces;

/// <summary>
/// Abstract base validator for all paginated queries.
/// 
/// Centralizes validation rules for pagination properties (Page, Limit) to avoid duplication.
/// All validators for paginated queries should inherit from this class.
/// 
/// Validation rules:
/// - Page: Must be greater than or equal to 1
/// - Limit: Must be between 1 and 100 (inclusive)
/// 
/// Specific query validators should inherit from this class and add their own filter-specific validations.
/// </summary>
/// <typeparam name="T">The type of paginated query to validate. Must implement <see cref="IPagedRequest"/>.</typeparam>
public abstract class PagedQueryValidator<T> : AbstractValidator<T>
    where T : IPagedRequest
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PagedQueryValidator{T}"/> class.
    /// Adds standard validation rules for Page and Limit properties.
    /// </summary>
    protected PagedQueryValidator()
    {
        // Validate Page: must be >= 1
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1)
            .WithMessage("Page must be greater than or equal to 1.");

        // Validate Limit: must be between 1 and 100
        RuleFor(x => x.Limit)
            .InclusiveBetween(1, 100)
            .WithMessage("Limit must be between 1 and 100.");
    }
}
