namespace Backend.Domain.Tasks;

/// <summary>
/// Represents a personal task.
/// </summary>
public sealed class TaskItem
{
    /// <summary>Unique task identity.</summary>
    public Guid Id { get; }

    /// <summary>Task title.</summary>
    public string Title { get; }

    /// <summary>Whether the task has been completed.</summary>
    public bool Completed { get; }

    private TaskItem(Guid id, string title)
    {
        Id = id;
        Title = title;
    }

    /// <summary>Creates an incomplete task with the supplied identity and title.</summary>
    public static TaskItem Create(Guid id, string title)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Task id cannot be empty.", nameof(id));

        return new TaskItem(id, title);
    }
}
