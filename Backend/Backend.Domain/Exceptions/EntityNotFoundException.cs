namespace Backend.Domain.Exceptions;

/// <summary>
/// Thrown when a required entity cannot be located in the data store.
/// Maps to HTTP 404 Not Found.
/// </summary>
public class EntityNotFoundException : DomainException
{
    /// <summary>The name of the entity type that was not found.</summary>
    public string EntityName { get; }

    /// <summary>The identifier that was used in the lookup.</summary>
    public object? EntityId { get; }

    public EntityNotFoundException(string entityName, object? entityId = null, int errorCode = 0)
        : base(BuildMessage(entityName, entityId), errorCode)
    {
        EntityName = entityName;
        EntityId   = entityId;
    }

    private static string BuildMessage(string entityName, object? entityId) =>
        entityId is not null
            ? $"{entityName} con id '{entityId}' no fue encontrado."
            : $"{entityName} no fue encontrado.";
}
