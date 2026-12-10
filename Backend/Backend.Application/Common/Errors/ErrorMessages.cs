namespace Backend.Application.Common.Errors;

/// <summary>
/// Domain-organized Spanish-language messages returned to the frontend for each error code.
/// </summary>
public static class ErrorMessages
{
    public static class General
    {
        public const string InternalError = "Ocurrió un error interno. Por favor contacte a soporte.";
        public const string ValidationError = "Uno o más campos tienen errores de validación.";
        public const string Unauthorized = "No está autenticado. Por favor inicie sesión.";
        public const string Forbidden = "No tiene permisos para realizar esta operación.";
    }

    public static class Users
    {
        public const string NotFound = "El usuario solicitado no existe.";
        public const string AlreadyExists = "Ya existe un usuario registrado con ese email.";
        public const string InvalidData = "Los datos del usuario no son válidos.";
    }
}
