using System.Reflection;
using System.Runtime.ExceptionServices;
using Backend.Domain.Common;

namespace Backend.UnitTests.Tasks;

/// <summary>Domain contract tests for task-1-1; these tests deliberately use no persistence infrastructure.</summary>
public sealed class TaskTests_task_1_1
{
    [Fact(DisplayName = "task-1-1-01: creates an active incomplete task with a stable identity and normalized title")]
    public void task_1_1_01()
    {
        var task = TaskDomain.Create("  Buy milk  ");
        var identity = TaskDomain.IdentityOf(task);

        Assert.False(TaskDomain.IsEmptyIdentity(identity));
        Assert.Equal(identity, TaskDomain.IdentityOf(task));
        Assert.Equal("Buy milk", TaskDomain.TitleOf(task));
        Assert.False(TaskDomain.IsCompleted(task));
        Assert.True(((ISoftDelete)task).IsActive);
    }

    [Theory(DisplayName = "task-1-1-02: rejects null, empty, and whitespace-only titles")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void task_1_1_02(string? title)
    {
        Assert.ThrowsAny<Exception>(() => TaskDomain.Create(title!));
    }

    [Fact(DisplayName = "task-1-1-03: completes and reopens a task using the two completion states")]
    public void task_1_1_03()
    {
        var task = TaskDomain.Create("Write tests");

        TaskDomain.Complete(task);
        Assert.True(TaskDomain.IsCompleted(task));

        TaskDomain.MarkIncomplete(task);
        Assert.False(TaskDomain.IsCompleted(task));
        Assert.Equal(2, TaskDomain.CompletionStateCount(task));
    }

    [Fact(DisplayName = "task-1-1-04: editing a title retains completion state and rejects blank replacements")]
    public void task_1_1_04()
    {
        var incomplete = TaskDomain.Create("Draft");
        TaskDomain.EditTitle(incomplete, "  Draft revised  ");
        Assert.Equal("Draft revised", TaskDomain.TitleOf(incomplete));
        Assert.False(TaskDomain.IsCompleted(incomplete));

        var completed = TaskDomain.Create("Review");
        TaskDomain.Complete(completed);
        TaskDomain.EditTitle(completed, "  Review revised  ");
        Assert.Equal("Review revised", TaskDomain.TitleOf(completed));
        Assert.True(TaskDomain.IsCompleted(completed));

        Assert.ThrowsAny<Exception>(() => TaskDomain.EditTitle(completed, " \t "));
        Assert.True(TaskDomain.IsCompleted(completed));
    }

    [Fact(DisplayName = "task-1-1-05: deactivates a task through the soft-delete domain contract")]
    public void task_1_1_05()
    {
        var task = TaskDomain.Create("Archive me");

        TaskDomain.Delete(task);

        var softDeletable = Assert.IsAssignableFrom<ISoftDelete>(task);
        Assert.False(softDeletable.IsActive);
    }

    private static class TaskDomain
    {
        private static readonly Assembly DomainAssembly = typeof(ISoftDelete).Assembly;
        private static readonly Type EntityType = DomainAssembly.GetTypes().SingleOrDefault(type =>
            type is { IsClass: true, IsAbstract: false } &&
            type.Namespace == "Backend.Domain.Tasks" &&
            type.GetProperty("Title", BindingFlags.Instance | BindingFlags.Public) is not null &&
            type.GetProperty("Id", BindingFlags.Instance | BindingFlags.Public) is not null)
            ?? throw new Xunit.Sdk.XunitException("A concrete Backend.Domain.Tasks task entity exposing Id and Title is required.");

        public static object Create(string title)
        {
            var factory = EntityType.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Where(method => method.Name is "Create" or "CreateNew")
                .Select(method => new { Method = method, Parameters = method.GetParameters() })
                .FirstOrDefault(candidate => candidate.Parameters.Count(parameter => parameter.ParameterType == typeof(string)) == 1 &&
                    candidate.Parameters.All(parameter => parameter.ParameterType == typeof(string) || parameter.IsOptional));

            if (factory is null)
                throw new Xunit.Sdk.XunitException("The task entity must expose a public Create/CreateNew factory accepting its title.");

            var arguments = factory.Parameters.Select(parameter => parameter.ParameterType == typeof(string) ? title : Type.Missing).ToArray();
            return Invoke(factory.Method, null, arguments)!;
        }

        public static object IdentityOf(object task) =>
            EntityType.GetProperty("Id", BindingFlags.Instance | BindingFlags.Public)!.GetValue(task)
            ?? throw new Xunit.Sdk.XunitException("A task identity cannot be null.");

        public static bool IsEmptyIdentity(object identity)
        {
            if (identity is Guid guid)
                return guid == Guid.Empty;

            var value = identity.GetType().GetProperty("Value", BindingFlags.Instance | BindingFlags.Public)?.GetValue(identity);
            return value is Guid guidValue && guidValue == Guid.Empty;
        }

        public static string TitleOf(object task) => (string)(EntityType.GetProperty("Title")!.GetValue(task)
            ?? throw new Xunit.Sdk.XunitException("A task title cannot be null."));

        public static bool IsCompleted(object task)
        {
            var completed = EntityType.GetProperty("IsCompleted", BindingFlags.Instance | BindingFlags.Public)?.GetValue(task);
            if (completed is bool value)
                return value;

            var status = EntityType.GetProperty("Status", BindingFlags.Instance | BindingFlags.Public)?.GetValue(task);
            if (status is not null)
                return string.Equals(status.ToString(), "Completed", StringComparison.Ordinal);

            throw new Xunit.Sdk.XunitException("The task must expose IsCompleted or a Status with Completed and Incomplete states.");
        }

        public static int CompletionStateCount(object task)
        {
            var status = EntityType.GetProperty("Status", BindingFlags.Instance | BindingFlags.Public)?.PropertyType;
            return status?.IsEnum == true ? Enum.GetValues(status).Length : 2;
        }

        public static void Complete(object task) => InvokeOperation(task, "Complete", "MarkComplete");
        public static void MarkIncomplete(object task) => InvokeOperation(task, "MarkIncomplete", "Reopen", "MarkPending");
        public static void Delete(object task) => InvokeOperation(task, "Delete", "Deactivate", "SoftDelete");

        public static void EditTitle(object task, string title)
        {
            var operation = EntityType.GetMethods(BindingFlags.Instance | BindingFlags.Public)
                .FirstOrDefault(method => method.Name is "UpdateTitle" or "EditTitle" or "Rename" &&
                    method.GetParameters() is var parameters && parameters.Length == 1 && parameters[0].ParameterType == typeof(string));
            if (operation is null)
                throw new Xunit.Sdk.XunitException("The task must expose a title-editing operation accepting one string.");

            Invoke(operation, task, [title]);
        }

        private static void InvokeOperation(object task, params string[] names)
        {
            var operation = EntityType.GetMethods(BindingFlags.Instance | BindingFlags.Public)
                .FirstOrDefault(method => names.Contains(method.Name) && method.GetParameters().Length == 0);
            if (operation is null)
                throw new Xunit.Sdk.XunitException($"The task must expose one of: {string.Join(", ", names)}.");

            Invoke(operation, task, []);
        }

        private static object? Invoke(MethodInfo method, object? instance, object?[] arguments)
        {
            try
            {
                return method.Invoke(instance, arguments);
            }
            catch (TargetInvocationException exception) when (exception.InnerException is not null)
            {
                ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
                throw;
            }
        }
    }
}
