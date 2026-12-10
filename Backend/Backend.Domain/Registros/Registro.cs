namespace Backend.Domain.Registros;

/// <summary>
/// Registro genérico de demostración (sin lógica de negocio).
/// Tabla <c>Registro</c>, PK <c>IdRegistro</c>, auditoría <c>FechaAlta</c> y <c>UsuarioAlta</c>.
/// </summary>
public sealed class Registro
{
    /// <summary>Identificador del registro.</summary>
    public int IdRegistro { get; private set; }

    /// <summary>Nombre descriptivo del registro.</summary>
    public string Nombre { get; private set; } = string.Empty;

    /// <summary>Descripción opcional.</summary>
    public string? Descripcion { get; private set; }

    /// <summary>Fecha de alta en UTC.</summary>
    public DateTime FechaAlta { get; private set; }

    /// <summary>Identificador (subject del token) del usuario que dio de alta el registro.</summary>
    public string UsuarioAlta { get; private set; } = string.Empty;

    /// <summary>Token de concurrencia optimista.</summary>
    public byte[] RowVersion { get; private set; } = [];

    private Registro()
    {
    }

    /// <summary>Crea un nuevo registro validado.</summary>
    public static Registro Create(string nombre, string? descripcion, string usuarioAlta)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nombre);
        ArgumentException.ThrowIfNullOrWhiteSpace(usuarioAlta);

        return new Registro
        {
            Nombre = nombre.Trim(),
            Descripcion = string.IsNullOrWhiteSpace(descripcion) ? null : descripcion.Trim(),
            FechaAlta = DateTime.UtcNow,
            UsuarioAlta = usuarioAlta
        };
    }

    /// <summary>Actualiza nombre y descripción.</summary>
    public void Update(string nombre, string? descripcion)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nombre);

        Nombre = nombre.Trim();
        Descripcion = string.IsNullOrWhiteSpace(descripcion) ? null : descripcion.Trim();
    }
}
