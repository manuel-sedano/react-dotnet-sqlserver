namespace Backend.Application.Services;

/// <summary>
/// Provides in-memory storage for personal tasks.
/// </summary>
public sealed class TaskService
{
    private readonly List<TaskItem> _tasks = [];
    private readonly object _syncRoot = new();

    /// <summary>
    /// Creates and stores a task in its initial incomplete state.
    /// </summary>
    /// <exception cref="ArgumentException">Thrown when <paramref name="title"/> is blank.</exception>
    public TaskItem Create(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("A task title is required.", nameof(title));
        }

        var task = new TaskItem(Guid.NewGuid().ToString("N"), title, Completed: false);
        lock (_syncRoot)
        {
            _tasks.Add(task);
        }

        return task;
    }

    /// <summary>
    /// Returns a snapshot of all tasks created by this service instance.
    /// </summary>
    public IReadOnlyList<TaskItem> List()
    {
        lock (_syncRoot)
        {
            return _tasks.ToList();
        }
    }
}

/// <summary>
/// The state of a personal task.
/// </summary>
public sealed record TaskItem(string Id, string Title, bool Completed);
