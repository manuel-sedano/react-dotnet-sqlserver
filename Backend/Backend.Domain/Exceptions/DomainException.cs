namespace Backend.Domain.Exceptions;

/// <summary>
/// Base class for all domain exceptions.
/// Carries a numeric error code from the entity/operation taxonomy.
/// </summary>
public class DomainException : Exception
{
    /// <summary>
    /// Numeric error code identifying the domain error (e.g., 50310).
    /// A value of 0 means no specific code has been assigned.
    /// </summary>
    public int ErrorCode { get; }

    public DomainException(string message, int errorCode = 0)
        : base(message)
    {
        ErrorCode = errorCode;
    }

    public DomainException(string message, int errorCode, Exception innerException)
        : base(message, innerException)
    {
        ErrorCode = errorCode;
    }
}
