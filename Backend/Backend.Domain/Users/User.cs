using Backend.Domain.Common;
using Backend.Domain.Security;

namespace Backend.Domain.Users;

/// <summary>
/// Represents a system user with authentication identity and role assignments.
/// </summary>
public sealed class ApplicationUser : AuditableEntity, ISoftDelete
{
    private readonly List<UserRole> userRoles = [];

    /// <summary>
    /// Gets the unique identifier for the user using YPF naming convention.
    /// </summary>
    public int IdUser { get; private set; }

    /// <summary>
    /// Gets the full name of the user.
    /// </summary>
    public string FullName { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the email address of the user. Must be unique across the system.
    /// </summary>
    public string Email { get; private set; } = string.Empty;

    /// <summary>
    /// Gets a value indicating whether the user is active.
    /// A value of <see langword="false"/> indicates the user is soft-deleted.
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Gets the read-only collection of role assignments for this user.
    /// </summary>
    public IReadOnlyCollection<UserRole> UserRoles => userRoles.AsReadOnly();

    /// <summary>
    /// Initializes a new instance of the <see cref="ApplicationUser"/> class.
    /// This constructor is reserved for Entity Framework Core use only.
    /// </summary>
    private ApplicationUser()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ApplicationUser"/> class with the specified identity data.
    /// </summary>
    /// <param name="idUser">The unique identifier for the user.</param>
    /// <param name="fullName">The full name of the user. Cannot be null or whitespace.</param>
    /// <param name="email">The email address of the user. Cannot be null or whitespace.</param>
    /// <param name="createdByUserId">The ID of the user who creates this record.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="fullName"/> or <paramref name="email"/> is null or whitespace.
    /// </exception>
    private ApplicationUser(int idUser, string fullName, string email, int createdByUserId)
        
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        IdUser = idUser;
        FullName = fullName.Trim();
        Email = email.Trim();
        IsActive = true;
    }

    /// <summary>
    /// Creates a new <see cref="ApplicationUser"/> instance with validated domain data.
    /// </summary>
    /// <param name="idUser">The unique identifier for the user.</param>
    /// <param name="fullName">The full name of the user.</param>
    /// <param name="email">The email address of the user.</param>
    /// <param name="createdByUserId">The ID of the user creating this record.</param>
    /// <returns>A new, active <see cref="ApplicationUser"/> instance.</returns>
    public static ApplicationUser Create(int idUser, string fullName, string email, int createdByUserId)
        => new(idUser, fullName, email, createdByUserId);

    /// <summary>
    /// Updates the profile information of the user.
    /// </summary>
    /// <param name="fullName">The new full name. Cannot be null or whitespace.</param>
    /// <param name="updatedByUserId">The ID of the user performing the update.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="fullName"/> is null or whitespace.</exception>
    public void UpdateProfile(string fullName, string email, int updatedByUserId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);

        FullName = fullName.Trim();
        Email = email.Trim();
        RecordUpdate(updatedByUserId);
    }

    /// <summary>
    /// Deactivates the user, performing a soft delete.
    /// </summary>
    /// <param name="updatedByUserId">The ID of the user performing the deactivation.</param>
    public void Deactivate(int updatedByUserId)
    {
        IsActive = false;
        RecordUpdate(updatedByUserId);
    }

    /// <summary>
    /// Reactivates a previously deactivated user.
    /// </summary>
    /// <param name="updatedByUserId">The ID of the user performing the reactivation.</param>
    public void Reactivate(int updatedByUserId)
    {
        IsActive = true;
        RecordUpdate(updatedByUserId);
    }
}
