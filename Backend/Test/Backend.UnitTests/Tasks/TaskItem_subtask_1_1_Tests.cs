using System.Reflection;
using Backend.Domain.ValueObjects;

namespace Backend.UnitTests.Tasks;

public sealed class TaskItemTests
{
    [Fact(DisplayName = "subtask-1-1-TC-01: supplied identity and title are preserved with an incomplete task")]
    public void CreateWithSuppliedIdentityAndTitlePreservesValuesAndStartsIncomplete()
    {
        // subtask-1-1-TC-01
        var id = Guid.NewGuid();
        const string title = "Submit expense report";

        var task = CreateTask(id, title);

        Assert.Equal(id, GetProperty<Guid>(task, "Id"));
        Assert.Equal(title, GetProperty<string>(task, "Title"));
        Assert.False(GetProperty<bool>(task, "Completed"));
    }

    [Fact(DisplayName = "subtask-1-1-TC-02: completion defaults to false through the public creation path")]
    public void CreateWithoutCompletionValueDefaultsToFalse()
    {
        // subtask-1-1-TC-02
        var task = CreateTask(Guid.NewGuid(), "Buy groceries");

        Assert.False(GetProperty<bool>(task, "Completed"));
    }

    [Fact(DisplayName = "subtask-1-1-TC-03: an empty task identity is rejected")]
    public void CreateWithEmptyIdentityThrowsArgumentException()
    {
        // subtask-1-1-TC-03
        var exception = Assert.Throws<ArgumentException>(() => CreateTask(Guid.Empty, "Buy groceries"));

        Assert.NotNull(exception);
    }

    private static object CreateTask(Guid id, string title)
    {
        var taskItemType = typeof(UserId).Assembly.GetType("Backend.Domain.Tasks.TaskItem")
            ?? throw new InvalidOperationException("Expected domain task model Backend.Domain.Tasks.TaskItem was not found.");

        var factory = taskItemType.GetMethod(
            "Create",
            BindingFlags.Public | BindingFlags.Static,
            [typeof(Guid), typeof(string)]);

        try
        {
            if (factory is not null)
            {
                return factory.Invoke(null, [id, title])
                    ?? throw new InvalidOperationException("TaskItem.Create returned null.");
            }

            var constructor = taskItemType.GetConstructor([typeof(Guid), typeof(string)]);
            if (constructor is not null)
            {
                return constructor.Invoke([id, title]);
            }
        }
        catch (TargetInvocationException exception) when (exception.InnerException is ArgumentException argumentException)
        {
            throw argumentException;
        }

        throw new InvalidOperationException(
            "TaskItem must expose either public Create(Guid, string) or a public TaskItem(Guid, string) construction path.");
    }

    private static T GetProperty<T>(object task, string propertyName)
    {
        var property = task.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"TaskItem must expose public property '{propertyName}'.");

        return Assert.IsType<T>(property.GetValue(task));
    }
}
