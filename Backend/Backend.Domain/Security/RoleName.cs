namespace Backend.Domain.Security;

/// <summary>
/// Enumeration representing the available role names within the system.
/// </summary>
public enum RoleName
{
    /// <summary>
    /// Role that grants full editing permissions over installations and related data.
    /// </summary>
    Edicion = 0,

    /// <summary>
    /// Role that grants read-only visualization permissions over installations and related data.
    /// </summary>
    Visualizacion = 1
}
