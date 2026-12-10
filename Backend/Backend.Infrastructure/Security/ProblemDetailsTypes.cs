namespace Backend.Infrastructure.Security;

/// <summary>
/// Standard URI identifiers for each ProblemDetails "type" field,
/// referencing the relevant RFC 9110 section per HTTP status class.
/// </summary>
public static class ProblemDetailsTypes
{
    public const string Validation        = "https://tools.ietf.org/html/rfc9110#section-15.5.1";
    public const string Unauthorized      = "https://tools.ietf.org/html/rfc9110#section-15.5.2";
    public const string Forbidden         = "https://tools.ietf.org/html/rfc9110#section-15.5.4";
    public const string NotFound          = "https://tools.ietf.org/html/rfc9110#section-15.5.5";
    public const string Conflict          = "https://tools.ietf.org/html/rfc9110#section-15.5.10";
    public const string UnprocessableEntity = "https://tools.ietf.org/html/rfc9110#section-15.5.21";
    public const string ServerError       = "https://tools.ietf.org/html/rfc9110#section-15.6.1";
}
