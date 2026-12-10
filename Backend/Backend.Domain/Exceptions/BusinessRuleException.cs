namespace Backend.Domain.Exceptions;

/// <summary>
/// Thrown when a business rule or constraint violation prevents an operation.
/// Maps to HTTP 409 Conflict.
/// </summary>
public class BusinessRuleException : DomainException
{
    public string? FieldName { get; }

    public BusinessRuleException(string message, int errorCode = 0, string? fieldName = null)
        : base(message, errorCode)
    {
        FieldName = fieldName;
    }
}
