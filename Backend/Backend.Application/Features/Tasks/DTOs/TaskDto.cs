namespace Backend.Application.Features.Tasks.DTOs;

/// <summary>Stable representation of a task returned by task use cases.</summary>
public sealed class TaskDto
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public bool IsCompleted { get; init; }
    public byte[] RowVersion { get; init; } = [];
}
