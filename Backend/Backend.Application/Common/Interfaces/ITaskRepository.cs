using Backend.Domain.Tasks;

namespace Backend.Application.Common.Interfaces;

/// <summary>
/// Persistence boundary for task use cases. List results preserve the repository's
/// stable order; mutations require the last observed concurrency token.
/// </summary>
public interface ITaskRepository
{
    /// <summary>Returns active tasks in a stable repository-defined order.</summary>
    Task<IReadOnlyList<TaskItem>> List(CancellationToken cancellationToken, string order = "stable");

    /// <summary>Finds an active task, or returns null when it does not exist.</summary>
    Task<TaskItem?> Get(Guid id, CancellationToken cancellationToken);

    /// <summary>Creates a task from a validated title.</summary>
    Task<TaskItem> Create(string title, CancellationToken cancellationToken);

    /// <summary>Updates a title when the supplied version is current.</summary>
    Task<TaskItem?> UpdateTitle(Guid id, string title, byte[] rowVersion, CancellationToken cancellationToken);

    /// <summary>Toggles completion when the supplied version is current.</summary>
    Task<TaskItem?> ToggleCompletion(Guid id, byte[] rowVersion, CancellationToken cancellationToken);

    /// <summary>Deletes a task when the supplied version is current.</summary>
    Task<bool> Delete(Guid id, byte[] rowVersion, CancellationToken cancellationToken);
}
