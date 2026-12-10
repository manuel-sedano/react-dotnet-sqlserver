namespace Backend.Application.Common.Errors;

/// <summary>
/// Represents a single error entry within the <see cref="ApiErrorResponse.Messages"/> array.
/// </summary>
public sealed class ApiErrorMessage
{
    /// <summary>
    /// Numeric domain error code (from the entity/operation taxonomy, e.g. 50310).
    /// 0 means no specific domain code is assigned.
    /// </summary>
    public int Code { get; init; }

    /// <summary>Localized, user-facing message resolved from the error catalog.</summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>
    /// Optional: name of the field or property that caused the error.
    /// Used primarily for validation errors.
    /// </summary>
    public string? Field { get; init; }

    /// <summary>Severity level: "error", "warning", or "info".</summary>
    public string Severity { get; init; } = "error";
}
