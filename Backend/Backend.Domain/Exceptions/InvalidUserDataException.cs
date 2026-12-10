namespace Backend.Domain.Exceptions;

public sealed class InvalidUserDataException : DomainException
{
    public InvalidUserDataException(string message)
        : base(message) { }
}
