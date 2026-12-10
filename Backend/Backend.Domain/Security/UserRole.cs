using Backend.Domain.Users;

namespace Backend.Domain.Security;

/// <summary>
/// Represents the many-to-many association between a <see cref="Users.ApplicationUser"/> and a <see cref="Role"/>.
/// Tracks when the role was assigned to the user.
/// </summary>
public sealed class UserRole
{
    /// <summary>
    /// Gets the identifier of the user this assignment belongs to using YPF naming convention.
    /// </summary>
    public int IdUser { get; private set; }

    /// <summary>
    /// Gets the identifier of the role assigned to the user using YPF naming convention.
    /// </summary>
    public int IdRole { get; private set; }

    /// <summary>
    /// Gets the UTC timestamp when this role was assigned to the user.
    /// </summary>
    public DateTime AssignedAt { get; private set; }

    /// <summary>
    /// Gets the user associated with this role assignment.
    /// </summary>
    public ApplicationUser User { get; private set; } = null!;

    /// <summary>
    /// Gets the role associated with this assignment.
    /// </summary>
    public Role Role { get; private set; } = null!;

    /// <summary>
    /// Initializes a new instance of the <see cref="UserRole"/> class.
    /// This constructor is reserved for Entity Framework Core use only.
    /// </summary>
    private UserRole()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="UserRole"/> class with the specified assignment data.
    /// </summary>
    /// <param name="idUser">The identifier of the user receiving the role.</param>
    /// <param name="idRole">The identifier of the role being assigned.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="idUser"/> or <paramref name="idRole"/> is less than or equal to zero.
    /// </exception>
    private UserRole(int idUser, int idRole)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(idUser);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(idRole);

        IdUser = idUser;
        IdRole = idRole;
        AssignedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Creates a new <see cref="UserRole"/> assignment with validated domain data.
    /// </summary>
    /// <param name="idUser">The identifier of the user receiving the role.</param>
    /// <param name="idRole">The identifier of the role being assigned.</param>
    /// <returns>A new <see cref="UserRole"/> instance representing the assignment.</returns>
    public static UserRole Create(int idUser, int idRole)
        => new(idUser, idRole);
}
