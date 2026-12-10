namespace Backend.Application.Common.Interfaces.Security;

/// <summary>
/// Contract for accessing the authenticated user's identity without depending on HttpContext directly.
/// </summary>
public interface ICurrentUserService
{
    /// <summary>Correo electrónico / UPN del usuario autenticado.</summary>
    string? Email { get; }

    /// <summary>Nombre completo del usuario autenticado.</summary>
    string? Name { get; }

    /// <summary>Lista de roles presentes en el token JWT.</summary>
    IEnumerable<string> Roles { get; }

    /// <summary>Indica si el usuario está autenticado.</summary>
    bool IsAuthenticated { get; }

    /// <summary>Obtiene el valor de un claim específico por tipo.</summary>
    /// <param name="claimType">Tipo del claim a buscar.</param>
    string? GetClaimValue(string claimType);
}
