using Backend.Domain.Common;

namespace Backend.Domain.Tasks;

/// <summary>
/// A task with a title, completion state, and soft-deletion support.
/// </summary>
public sealed class Task : ISoftDelete
{
    public TaskId Id { get; private set; } = null!;
    public string Title { get; private set; } = string.Empty;
    public bool IsCompleted { get; private set; }
    public bool IsActive { get; private set; } = true;

    private Task()
    {
    }

    private Task(TaskId id, string title)
    {
        Id = id;
        Title = NormalizeTitle(title);
        IsActive = true;
    }

    public static Task Create(string title) => new(TaskId.CreateNew(), title);

    public static Task Create(TaskId id, string title)
    {
        ArgumentNullException.ThrowIfNull(id);
        return new Task(id, title);
    }

    public void Complete() => IsCompleted = true;

    public void MarkIncomplete() => IsCompleted = false;

    public void UpdateTitle(string title) => Title = NormalizeTitle(title);

    public void Delete() => IsActive = false;

    private static string NormalizeTitle(string title)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        return title.Trim();
    }
}
