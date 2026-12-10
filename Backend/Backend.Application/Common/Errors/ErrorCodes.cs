namespace Backend.Application.Common.Errors;

/// <summary>
/// Domain-organized constants for all API error codes (UPPER_SNAKE_CASE).
/// </summary>
public static class ErrorCodes
{
    public static class General
    {
        public const string InternalError = "INTERNAL_ERROR";
        public const string ValidationError = "VALIDATION_ERROR";
        public const string Unauthorized = "UNAUTHORIZED";
        public const string Forbidden = "FORBIDDEN";
        public const string InvalidArgument = "INVALID_ARGUMENT";
    }

    public static class Users
    {
        public const string NotFound = "USER_NOT_FOUND";
        public const string AlreadyExists = "USER_ALREADY_EXISTS";
        public const string InvalidData = "USER_INVALID_DATA";
        public const string DeactivationError = "USER_DEACTIVATION_ERROR";
    }
}
