using Backend.Domain.Common;

namespace Backend.Domain.Tasks;

/// <summary>
/// Persistence-independent identity for a task.
/// </summary>
public sealed class TaskId : ValueObject
{
    public Guid Value { get; }

    private TaskId(Guid value)
    {
        Value = value;
    }

    public static TaskId Create(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("TaskId cannot be empty.", nameof(value));

        return new TaskId(value);
    }

    public static TaskId CreateNew() => new(Guid.NewGuid());

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value.ToString();
}
