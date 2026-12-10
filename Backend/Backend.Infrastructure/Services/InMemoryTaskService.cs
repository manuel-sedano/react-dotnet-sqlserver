namespace Backend.Infrastructure.Services;

/// <summary>
/// Stores personal tasks for the lifetime of a service instance.
/// </summary>
public sealed class InMemoryTaskService
{
    private readonly List<InMemoryTask> _tasks = [];

    public Task<InMemoryTask> CreateAsync(string title, CancellationToken ct)
    {
        ValidateTitle(title);
        ct.ThrowIfCancellationRequested();

        var task = new InMemoryTask(Guid.NewGuid(), title, Completed: false);
        _tasks.Add(task);
        return Task.FromResult(task);
    }

    public Task<IReadOnlyList<InMemoryTask>> ListAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyList<InMemoryTask>>(_tasks.ToList());
    }

    public Task<bool> RenameAsync(Guid id, string title, CancellationToken ct)
    {
        ValidateTitle(title);
        ct.ThrowIfCancellationRequested();

        var index = FindIndex(id);
        if (index < 0)
            return Task.FromResult(false);

        _tasks[index] = _tasks[index] with { Title = title };
        return Task.FromResult(true);
    }

    public Task<bool> CompleteAsync(Guid id, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var index = FindIndex(id);
        if (index < 0)
            return Task.FromResult(false);

        _tasks[index] = _tasks[index] with { Completed = true };
        return Task.FromResult(true);
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var index = FindIndex(id);
        if (index < 0)
            return Task.FromResult(false);

        _tasks.RemoveAt(index);
        return Task.FromResult(true);
    }

    private int FindIndex(Guid id) => _tasks.FindIndex(task => task.Id == id);

    private static void ValidateTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Task title cannot be blank.", nameof(title));
    }
}

/// <summary>A task in an <see cref="InMemoryTaskService"/> collection.</summary>
public sealed record InMemoryTask(Guid Id, string Title, bool Completed);
