namespace Backend.Domain.Common;

/// <summary>
/// Defines the contract for entities that support soft delete functionality.
/// </summary>
public interface ISoftDelete
{
    /// <summary>
    /// Gets a value indicating whether the entity is active.
    /// A value of false indicates the entity is soft-deleted.
    /// </summary>
    bool IsActive { get; }
}
