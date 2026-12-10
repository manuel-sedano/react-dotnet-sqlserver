namespace Backend.Domain.Exceptions;

/// <summary>
/// Thrown when a user entity cannot be located.
/// Maps to HTTP 404 Not Found.
/// </summary>
public sealed class UserNotFoundException : EntityNotFoundException
{
    public UserNotFoundException(Guid userId)
        : base("Usuario", userId) { }

    public UserNotFoundException(string userId)
        : base("Usuario", userId) { }
}
