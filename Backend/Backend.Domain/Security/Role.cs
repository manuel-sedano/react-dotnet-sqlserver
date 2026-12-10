using Backend.Domain.Common;

namespace Backend.Domain.Security;

/// <summary>
/// Represents a security role that can be assigned to users within the system.
/// </summary>
public sealed class Role 
{
    private readonly List<UserRole> userRoles = [];

    /// <summary>
    /// Gets the unique identifier for the role using YPF naming convention.
    /// </summary>
    public int IdRole { get; private set; }

    /// <summary>
    /// Gets the role name enumeration value that uniquely identifies this role.
    /// </summary>
    public RoleName Name { get; private set; }

    /// <summary>
    /// Gets the human-readable description of this role and its permissions.
    /// </summary>
    public string Description { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the read-only collection of user-role assignments associated with this role.
    /// </summary>
    public IReadOnlyCollection<UserRole> UserRoles => userRoles.AsReadOnly();

    /// <summary>
    /// Initializes a new instance of the <see cref="Role"/> class.
    /// This constructor is reserved for Entity Framework Core use only.
    /// </summary>
    private Role()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Role"/> class with the specified data.
    /// </summary>
    /// <param name="idRole">The unique identifier for the role.</param>
    /// <param name="name">The <see cref="RoleName"/> enumeration value for this role.</param>
    /// <param name="description">The description of the role. Cannot be null or whitespace.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="description"/> is null or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="name"/> is not a defined enum value.</exception>
    private Role(int idRole, RoleName name, string description)
        
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        if (!Enum.IsDefined(name))
            throw new ArgumentOutOfRangeException(nameof(name), name, "The specified role name is not a valid RoleName value.");

        IdRole = idRole;
        Name = name;
        Description = description.Trim();
    }

    /// <summary>
    /// Creates a new <see cref="Role"/> instance with validated domain data.
    /// </summary>
    /// <param name="idRole">The unique identifier for the role.</param>
    /// <param name="name">The <see cref="RoleName"/> value that identifies the role.</param>
    /// <param name="description">The description of the role's permissions and purpose.</param>
    /// <returns>A new <see cref="Role"/> instance.</returns>
    public static Role Create(int idRole, RoleName name, string description)
        => new(idRole, name, description);

    /// <summary>
    /// Updates the description of the role.
    /// </summary>
    /// <param name="description">The new description. Cannot be null or whitespace.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="description"/> is null or whitespace.</exception>
    public void UpdateDescription(string description)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        Description = description.Trim();
    }
}
