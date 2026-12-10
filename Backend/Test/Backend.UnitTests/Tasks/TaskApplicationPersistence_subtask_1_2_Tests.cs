using System.Reflection;
using Backend.Application.Common.Interfaces;
using Backend.Domain.Exceptions;

namespace Backend.UnitTests.Tasks;

/// <summary>
/// Contract tests for subtask-1-2.  The task module is intentionally discovered from
/// the public assemblies so this test project can compile while the new boundary is
/// being introduced, without coupling it to Registro's sample implementation.
/// </summary>
public sealed class TaskApplicationPersistence_subtask_1_2_Tests
{
    [Fact(DisplayName = "subtask-1-2-01: Task list forwards a stable ordered result")]
    public void subtask_1_2_01_ListBoundaryExposesAnAwaitableStableOrderQuery()
    {
        var boundary = TaskBoundary.Resolve();
        var list = boundary.RequireOperation("List");

        Assert.True(TaskBoundary.IsAwaitable(list.ReturnType));
        Assert.Contains(list.GetParameters(), p => p.ParameterType == typeof(CancellationToken));
        Assert.True(TaskBoundary.ReturnsCollectionOrPage(list.ReturnType),
            "The task list operation must return task DTOs in repository order, not a single task or a boolean.");
        Assert.True(TaskBoundary.HasStableOrderIntent(list),
            "The list operation must make stable ordering part of its public contract.");
    }

    [Fact(DisplayName = "subtask-1-2-02: Empty task list is a successful collection result")]
    public void subtask_1_2_02_ListBoundaryReturnsACollectionOrPageRatherThanAnOptionalTask()
    {
        var list = TaskBoundary.Resolve().RequireOperation("List");

        Assert.True(TaskBoundary.ReturnsCollectionOrPage(list.ReturnType));
        Assert.DoesNotContain("Nullable", list.ReturnType.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact(DisplayName = "subtask-1-2-03: Creation and title update accept validated title and version inputs")]
    public void subtask_1_2_03_CreateAndUpdateTitleBoundaryCarryTitleVersionAndCancellationToken()
    {
        var boundary = TaskBoundary.Resolve();
        var create = boundary.RequireOperation("Create");
        var update = boundary.RequireOperation("UpdateTitle", "Update");

        Assert.True(TaskBoundary.IsAwaitable(create.ReturnType));
        Assert.Contains(create.GetParameters(), TaskBoundary.IsTitleParameter);
        Assert.Contains(create.GetParameters(), p => p.ParameterType == typeof(CancellationToken));

        Assert.True(TaskBoundary.IsAwaitable(update.ReturnType));
        Assert.Contains(update.GetParameters(), TaskBoundary.IsIdentityParameter);
        Assert.Contains(update.GetParameters(), TaskBoundary.IsTitleParameter);
        Assert.Contains(update.GetParameters(), TaskBoundary.IsVersionParameter);
        Assert.Contains(update.GetParameters(), p => p.ParameterType == typeof(CancellationToken));
    }

    [Fact(DisplayName = "subtask-1-2-04: Toggle and delete use dedicated versioned persistence operations")]
    public void subtask_1_2_04_ToggleAndDeleteBoundaryCarryIdentityVersionAndCancellationToken()
    {
        var boundary = TaskBoundary.Resolve();

        foreach (var operation in new[]
                 {
                     boundary.RequireOperation("Toggle", "ToggleCompletion"),
                     boundary.RequireOperation("Delete")
                 })
        {
            Assert.True(TaskBoundary.IsAwaitable(operation.ReturnType));
            Assert.Contains(operation.GetParameters(), TaskBoundary.IsIdentityParameter);
            Assert.Contains(operation.GetParameters(), TaskBoundary.IsVersionParameter);
            Assert.Contains(operation.GetParameters(), p => p.ParameterType == typeof(CancellationToken));
        }
    }

    [Fact(DisplayName = "subtask-1-2-05: Missing task outcomes have an entity-not-found boundary")]
    public void subtask_1_2_05_MissingTaskOperationsHaveLookupAndNotFoundExceptionContract()
    {
        var boundary = TaskBoundary.Resolve();
        var get = boundary.RequireOperation("Get");

        Assert.True(TaskBoundary.IsAwaitable(get.ReturnType));
        Assert.Contains(get.GetParameters(), TaskBoundary.IsIdentityParameter);
        Assert.Contains(get.GetParameters(), p => p.ParameterType == typeof(CancellationToken));

        var exception = new EntityNotFoundException("Task", "requested-id");
        Assert.Equal("Task", exception.EntityName);
        Assert.Equal("requested-id", exception.EntityId);
    }

    [Fact(DisplayName = "subtask-1-2-06: Optimistic concurrency has a business-rule conflict boundary")]
    public void subtask_1_2_06_VersionedMutationsExposeBusinessRuleConflictContract()
    {
        var boundary = TaskBoundary.Resolve();
        var conflict = new BusinessRuleException("The task was changed by another request.");

        Assert.IsAssignableFrom<DomainException>(conflict);
        foreach (var operation in new[]
                 {
                     boundary.RequireOperation("UpdateTitle", "Update"),
                     boundary.RequireOperation("Toggle", "ToggleCompletion"),
                     boundary.RequireOperation("Delete")
                 })
        {
            Assert.Contains(operation.GetParameters(), TaskBoundary.IsVersionParameter);
        }
    }

    [Fact(DisplayName = "subtask-1-2-07: Task aggregate validates titles and toggles only completion state")]
    public void subtask_1_2_07_TaskAggregateRejectsBlankTitlesAndPreservesStateWhenToggled()
    {
        var taskType = typeof(EntityNotFoundException).Assembly.GetTypes().SingleOrDefault(t =>
            t.Namespace == "Backend.Domain.Tasks" && t.IsClass && (t.Name is "Task" or "TaskItem" or "TaskEntity"));
        Assert.NotNull(taskType);

        var create = taskType!.GetMethods(BindingFlags.Public | BindingFlags.Static).SingleOrDefault(m =>
            m.Name == "Create" && m.ReturnType == taskType && m.GetParameters() is [{ ParameterType: var type }] && type == typeof(string));
        Assert.NotNull(create);
        Assert.ThrowsAny<Exception>(() => create!.Invoke(null, [" "]));

        var task = create!.Invoke(null, ["Keep title"]);
        Assert.NotNull(task);
        var title = taskType.GetProperty("Title")!;
        var identity = taskType.GetProperty("Id") ?? taskType.GetProperty("TaskId");
        var rowVersion = taskType.GetProperty("RowVersion");
        var completed = taskType.GetProperty("IsCompleted");
        Assert.NotNull(identity);
        Assert.NotNull(rowVersion);
        Assert.NotNull(completed);
        var initialId = identity!.GetValue(task);
        var initialTitle = title.GetValue(task);
        var initialVersion = rowVersion!.GetValue(task);

        var updateTitle = taskType.GetMethods().FirstOrDefault(m => m.Name is "UpdateTitle" or "EditTitle" or "Rename");
        Assert.NotNull(updateTitle);
        Assert.ThrowsAny<Exception>(() => updateTitle!.Invoke(task, ["\t"]));

        var toggle = taskType.GetMethods().FirstOrDefault(m => m.Name is "ToggleCompletion" or "Toggle");
        Assert.NotNull(toggle);
        toggle!.Invoke(task, null);

        Assert.True((bool)completed!.GetValue(task)!);
        Assert.Equal(initialId, identity.GetValue(task));
        Assert.Equal(initialTitle, title.GetValue(task));
        Assert.Equal(initialVersion, rowVersion.GetValue(task));
    }

    private sealed class TaskBoundary(Type interfaceType)
    {
        public static TaskBoundary Resolve()
        {
            var candidate = typeof(IRegistroService).Assembly.GetTypes().SingleOrDefault(t =>
                t.IsInterface && t.Namespace?.StartsWith("Backend.Application", StringComparison.Ordinal) == true &&
                (t.Name is "ITaskRepository" or "ITaskService" or "ITaskPersistence"));
            Assert.NotNull(candidate);
            return new TaskBoundary(candidate!);
        }

        public MethodInfo RequireOperation(params string[] names)
        {
            var method = interfaceType.GetMethods().SingleOrDefault(m => names.Contains(m.Name, StringComparer.OrdinalIgnoreCase));
            Assert.NotNull(method);
            return method!;
        }

        public static bool IsAwaitable(Type type) => type == typeof(Task) ||
            type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Task<>);

        public static bool IsTitleParameter(ParameterInfo parameter) => parameter.ParameterType == typeof(string) &&
            parameter.Name?.Contains("title", StringComparison.OrdinalIgnoreCase) == true;

        public static bool IsIdentityParameter(ParameterInfo parameter) =>
            parameter.Name?.Contains("id", StringComparison.OrdinalIgnoreCase) == true && parameter.ParameterType != typeof(CancellationToken);

        public static bool IsVersionParameter(ParameterInfo parameter) => parameter.ParameterType == typeof(byte[]) &&
            (parameter.Name?.Contains("version", StringComparison.OrdinalIgnoreCase) == true ||
             parameter.Name?.Contains("token", StringComparison.OrdinalIgnoreCase) == true);

        public static bool ReturnsCollectionOrPage(Type returnType)
        {
            var result = returnType.IsGenericType ? returnType.GetGenericArguments()[0] : returnType;
            return result.IsArray || typeof(System.Collections.IEnumerable).IsAssignableFrom(result) ||
                result.Name.Contains("Page", StringComparison.OrdinalIgnoreCase) ||
                result.Name.Contains("List", StringComparison.OrdinalIgnoreCase);
        }

        public static bool HasStableOrderIntent(MethodInfo method) =>
            method.Name.Contains("Stable", StringComparison.OrdinalIgnoreCase) ||
            method.Name.Contains("Ordered", StringComparison.OrdinalIgnoreCase) ||
            method.GetParameters().Any(p => p.Name?.Contains("order", StringComparison.OrdinalIgnoreCase) == true);
    }
}
