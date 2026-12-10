using Backend.Application.Common.Interfaces;
using Backend.Application.Common.Interfaces.Security;
using Backend.Application.Common.Pagination;
using Backend.Application.Features.Tasks.DTOs;
using Backend.Domain.Exceptions;

namespace Backend.Application.Features.Tasks.Handlers;

/// <summary>Delegates stable, ordered task listing to the persistence boundary.</summary>
public sealed class ListTasksHandler(ITaskService service)
{
    public Task<PaginatedResponse<TaskDto>> Handle(int page, int limit, string order, CancellationToken ct) =>
        service.ListAsync(page, limit, order, ct);
}

/// <summary>Creates tasks under the authenticated actor identity.</summary>
public sealed class CreateTaskHandler(ITaskService service, ICurrentUserService currentUser)
{
    public Task<TaskDto> Handle(string title, CancellationToken ct)
    {
        var actor = currentUser.GetClaimValue("sub");
        if (string.IsNullOrWhiteSpace(actor))
            throw new UnauthorizedAccessException("Identidad de usuario inválida.");
        return service.CreateAsync(title, actor, ct);
    }
}

/// <summary>Gets one task or signals its absence with the domain not-found exception.</summary>
public sealed class GetTaskHandler(ITaskService service)
{
    public async Task<TaskDto> Handle(int id, CancellationToken ct) =>
        await service.GetAsync(id, ct) ?? throw new EntityNotFoundException("Task", id);
}

/// <summary>Updates a task title using its optimistic-concurrency token.</summary>
public sealed class UpdateTaskTitleHandler(ITaskService service)
{
    public async Task Handle(int id, string title, byte[] rowVersion, CancellationToken ct)
    {
        if (!await service.UpdateTitleAsync(id, title, rowVersion, ct))
            throw new EntityNotFoundException("Task", id);
    }
}

/// <summary>Toggles completion using its optimistic-concurrency token.</summary>
public sealed class ToggleTaskCompletionHandler(ITaskService service)
{
    public async Task Handle(int id, byte[] rowVersion, CancellationToken ct)
    {
        if (!await service.ToggleCompletionAsync(id, rowVersion, ct))
            throw new EntityNotFoundException("Task", id);
    }
}

/// <summary>Deletes a task using its optimistic-concurrency token.</summary>
public sealed class DeleteTaskHandler(ITaskService service)
{
    public async Task Handle(int id, byte[] rowVersion, CancellationToken ct)
    {
        if (!await service.DeleteAsync(id, rowVersion, ct))
            throw new EntityNotFoundException("Task", id);
    }
}
