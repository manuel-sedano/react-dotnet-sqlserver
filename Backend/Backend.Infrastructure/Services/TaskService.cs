using Backend.Application.Common.Interfaces;
using Backend.Application.Common.Pagination;
using Backend.Application.Features.Tasks.DTOs;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Services;

/// <summary>EF Core persistence adapter for durable task records.</summary>
public sealed class TaskService(AppDbContext db) : ITaskService
{
    public async Task<PaginatedResponse<TaskDto>> ListAsync(int page, int limit, string order, CancellationToken ct)
    {
        var ascending = !string.Equals(order, "desc", StringComparison.OrdinalIgnoreCase);
        var query = db.Tasks.AsNoTracking().Where(task => task.IsActive);
        var total = await query.CountAsync(ct);
        var ordered = ascending
            ? query.OrderBy(task => EF.Property<int>(task, "StableOrder")).ThenBy(task => task.Id.Value)
            : query.OrderByDescending(task => EF.Property<int>(task, "StableOrder")).ThenByDescending(task => task.Id.Value);
        var rows = await ordered.Skip((page - 1) * limit).Take(limit).ToListAsync(ct);
        return new PaginatedResponse<TaskDto>
        {
            Data = rows.Select(ToDto).ToArray(),
            Page = page,
            Limit = limit,
            Total = total
        };
    }

    public async Task<TaskDto?> GetAsync(int id, CancellationToken ct)
    {
        var task = await db.Tasks.AsNoTracking().SingleOrDefaultAsync(task => task.Id.Value.GetHashCode() == id, ct);
        return task is null ? null : ToDto(task);
    }

    public async Task<TaskDto> CreateAsync(string title, string actor, CancellationToken ct)
    {
        var task = Backend.Domain.Tasks.Task.Create(title);
        db.Tasks.Add(task);
        await db.SaveChangesAsync(ct);
        return ToDto(task);
    }

    public Task<bool> UpdateTitleAsync(int id, string title, byte[] rowVersion, CancellationToken ct) =>
        UpdateAsync(id, rowVersion, task => task.UpdateTitle(title), ct);

    public Task<bool> ToggleCompletionAsync(int id, byte[] rowVersion, CancellationToken ct) =>
        UpdateAsync(id, rowVersion, task => { if (task.IsCompleted) task.MarkIncomplete(); else task.Complete(); }, ct);

    public Task<bool> DeleteAsync(int id, byte[] rowVersion, CancellationToken ct) =>
        UpdateAsync(id, rowVersion, task => task.Delete(), ct);

    private async Task<bool> UpdateAsync(int id, byte[] rowVersion, Action<Backend.Domain.Tasks.Task> update, CancellationToken ct)
    {
        var task = await db.Tasks.SingleOrDefaultAsync(task => task.Id.Value.GetHashCode() == id, ct);
        if (task is null) return false;
        db.Entry(task).Property("RowVersion").OriginalValue = rowVersion;
        update(task);
        try { return await db.SaveChangesAsync(ct) == 1; }
        catch (DbUpdateConcurrencyException) { return false; }
    }

    private static TaskDto ToDto(Backend.Domain.Tasks.Task task) => new()
    {
        Id = task.Id.Value.GetHashCode(),
        Title = task.Title,
        IsCompleted = task.IsCompleted,
        RowVersion = []
    };
}
