using Backend.Application.Common.Pagination;
using Backend.Application.Features.Tasks.DTOs;

namespace Backend.Application.Common.Interfaces;

/// <summary>
/// Persistence boundary for task use cases. Implementations preserve the requested ordering
/// and use the supplied row-version token for optimistic concurrency checks.
/// </summary>
public interface ITaskService
{
    Task<PaginatedResponse<TaskDto>> ListAsync(int page, int limit, string order, CancellationToken ct);
    Task<TaskDto?> GetAsync(int id, CancellationToken ct);
    Task<TaskDto> CreateAsync(string title, string actor, CancellationToken ct);
    Task<bool> UpdateTitleAsync(int id, string title, byte[] rowVersion, CancellationToken ct);
    Task<bool> ToggleCompletionAsync(int id, byte[] rowVersion, CancellationToken ct);
    Task<bool> DeleteAsync(int id, byte[] rowVersion, CancellationToken ct);
}
