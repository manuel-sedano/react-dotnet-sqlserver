using Backend.Application.Common.Interfaces;
using Backend.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Persistence;

/// <summary>EF Core persistence adapter for durable task records.</summary>
public sealed class TaskRepository(AppDbContext db) : ITaskRepository
{
    public Task<IReadOnlyList<TaskItem>> List(CancellationToken cancellationToken) => List(cancellationToken, "stable");

    public async Task<IReadOnlyList<TaskItem>> List(CancellationToken cancellationToken, string order = "stable")
    {
        cancellationToken.ThrowIfCancellationRequested();
        return await db.Tasks.AsNoTracking()
            .OrderBy(task => task.SortOrder)
            .ThenBy(task => task.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<TaskItem?> Get(Guid id, CancellationToken cancellationToken) =>
        db.Tasks.SingleOrDefaultAsync(task => task.Id == id, cancellationToken);

    public async Task<TaskItem> Create(string title, CancellationToken cancellationToken)
    {
        var task = TaskItem.Create(title);
        db.Tasks.Add(task);
        await db.SaveChangesAsync(cancellationToken);
        return task;
    }

    public async Task<TaskItem?> UpdateTitle(Guid id, string title, byte[] rowVersion, CancellationToken cancellationToken)
    {
        var task = await db.Tasks.SingleOrDefaultAsync(task => task.Id == id, cancellationToken);
        if (task is null) return null;
        db.Entry(task).Property(task => task.RowVersion).OriginalValue = rowVersion;
        task.UpdateTitle(title);
        await db.SaveChangesAsync(cancellationToken);
        return task;
    }

    public async Task<TaskItem?> ToggleCompletion(Guid id, byte[] rowVersion, CancellationToken cancellationToken)
    {
        var task = await db.Tasks.SingleOrDefaultAsync(task => task.Id == id, cancellationToken);
        if (task is null) return null;
        db.Entry(task).Property(task => task.RowVersion).OriginalValue = rowVersion;
        task.ToggleCompletion();
        await db.SaveChangesAsync(cancellationToken);
        return task;
    }

    public async Task<bool> Delete(Guid id, byte[] rowVersion, CancellationToken cancellationToken)
    {
        var task = await db.Tasks.SingleOrDefaultAsync(task => task.Id == id, cancellationToken);
        if (task is null) return false;
        db.Entry(task).Property(task => task.RowVersion).OriginalValue = rowVersion;
        db.Tasks.Remove(task);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
