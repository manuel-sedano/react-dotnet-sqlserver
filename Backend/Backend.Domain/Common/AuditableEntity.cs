using System.ComponentModel.DataAnnotations;

namespace Backend.Domain.Common;

/// <summary>
/// Base class for auditable entities that track creation and modification metadata.
/// </summary>
public abstract class AuditableEntity 
{
    /// <summary>
    /// Gets the timestamp when the entity was created in UTC.
    /// </summary>
    public DateTime CreatedAt { get; protected set; }

    /// <summary>
    /// Gets the identifier of the user who created the entity using YPF naming convention.
    /// </summary>
    public int IdCreatedByUser { get; protected set; }

    /// <summary>
    /// Gets the timestamp when the entity was last updated in UTC, or null if never updated.
    /// </summary>
    public DateTime? UpdatedAt { get; protected set; }

    /// <summary>
    /// Gets the identifier of the user who last updated the entity using YPF naming convention, or null if never updated.
    /// </summary>
    public int? IdUpdatedByUser { get; protected set; }

    /// <summary>
    /// Gets the concurrency token used for optimistic concurrency control.
    /// </summary>
    [Timestamp]
    public byte[] RowVersion { get; protected set; } = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="AuditableEntity"/> class.
    /// </summary>
    /// <param name="id">The entity identifier.</param>
    /// <param name="createdByUserId">The ID of the user who created the entity.</param>
    protected AuditableEntity( int createdByUserId)       
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(createdByUserId);

        IdCreatedByUser = createdByUserId;
        CreatedAt = DateTime.UtcNow;
    }

#pragma warning disable CS8618
    /// <summary>
    /// Initializes a new instance of the <see cref="AuditableEntity"/> class.
    /// This constructor is for Entity Framework Core use only.
    /// </summary>
    protected AuditableEntity()
    {
    }
#pragma warning restore CS8618

    /// <summary>
    /// Records an update to the entity with audit information.
    /// </summary>
    /// <param name="updatedByUserId">The ID of the user performing the update.</param>
    protected void RecordUpdate(int updatedByUserId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(updatedByUserId);

        IdUpdatedByUser = updatedByUserId;
        UpdatedAt = DateTime.UtcNow;
    }
}
