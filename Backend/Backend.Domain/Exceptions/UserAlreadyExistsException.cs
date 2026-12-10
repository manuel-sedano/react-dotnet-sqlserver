namespace Backend.Domain.Exceptions;

/// <summary>
/// Thrown when attempting to create a user with an email that already exists.
/// Maps to HTTP 409 Conflict.
/// </summary>
public sealed class UserAlreadyExistsException : BusinessRuleException
{
    public UserAlreadyExistsException(string email)
        : base($"Ya existe un usuario registrado con el email '{email}'.", fieldName: "email") { }
}
