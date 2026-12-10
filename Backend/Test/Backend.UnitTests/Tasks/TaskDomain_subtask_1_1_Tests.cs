using System.Reflection;
using System.Runtime.ExceptionServices;
using Backend.Domain.Common;

namespace Backend.UnitTests.Tasks;

/// <summary>
/// Domain contract tests for subtask-1-1. The tests deliberately use the public
/// task-domain contract only; they do not involve EF Core or any persistence store.
/// </summary>
public sealed class TaskDomain_subtask_1_1_Tests
{
    [Fact(DisplayName = "subtask-1-1-TC01: Create a task with a valid non-blank title and persistence-independent identity")]
    public void subtask_1_1_TC01_CreatesAnActiveIncompleteTaskWithTrimmedTitleAndStableIdentity()
    {
        var contract = TaskDomainContract.Resolve();

        var task = contract.Create("  Plan release  ");
        var identity = contract.GetIdentity(task);

        Assert.NotEqual(Guid.Empty, identity);
        Assert.Equal("Plan release", contract.GetTitle(task));
        Assert.False(contract.IsCompleted(task));
        Assert.True(contract.IsActive(task));
        Assert.Equal(identity, contract.GetIdentity(task));
    }

    [Fact(DisplayName = "subtask-1-1-TC02: Reject invalid task titles at creation")]
    public void subtask_1_1_TC02_RejectsNullEmptyAndWhitespaceTitlesAtCreation()
    {
        var contract = TaskDomainContract.Resolve();

        foreach (var title in new string?[] { null, string.Empty, "   " })
        {
            var exception = Record.Exception(() => contract.Create(title!));

            Assert.NotNull(exception);
            Assert.False(exception is InvalidOperationException, exception.Message);
        }
    }

    [Fact(DisplayName = "subtask-1-1-TC03: Edit a task title")]
    public void subtask_1_1_TC03_EditsATitleUsingTheSameTrimmingRuleWithoutChangingOtherState()
    {
        var contract = TaskDomainContract.Resolve();
        var task = contract.Create("Initial title");
        var identity = contract.GetIdentity(task);
        var completed = contract.IsCompleted(task);
        var active = contract.IsActive(task);

        contract.EditTitle(task, "  Revised title  ");

        Assert.Equal("Revised title", contract.GetTitle(task));
        Assert.Equal(identity, contract.GetIdentity(task));
        Assert.Equal(completed, contract.IsCompleted(task));
        Assert.Equal(active, contract.IsActive(task));
    }

    [Fact(DisplayName = "subtask-1-1-TC04: Reject invalid task titles during editing")]
    public void subtask_1_1_TC04_RejectsInvalidReplacementTitlesAndRetainsTheExistingTitle()
    {
        var contract = TaskDomainContract.Resolve();

        foreach (var title in new string?[] { null, string.Empty, "   " })
        {
            var task = contract.Create("Original title");
            var exception = Record.Exception(() => contract.EditTitle(task, title!));

            Assert.NotNull(exception);
            Assert.False(exception is InvalidOperationException, exception.Message);
            Assert.Equal("Original title", contract.GetTitle(task));
        }
    }

    [Fact(DisplayName = "subtask-1-1-TC05: Preserve completion state when editing a title")]
    public void subtask_1_1_TC05_PreservesIncompleteAndCompletedStatesWhenEditingATitle()
    {
        var contract = TaskDomainContract.Resolve();
        var incompleteTask = contract.Create("Incomplete");
        var completedTask = contract.Create("Completed");
        contract.MarkComplete(completedTask);

        contract.EditTitle(incompleteTask, "Renamed incomplete");
        contract.EditTitle(completedTask, "Renamed completed");

        Assert.False(contract.IsCompleted(incompleteTask));
        Assert.True(contract.IsCompleted(completedTask));
    }

    [Fact(DisplayName = "subtask-1-1-TC06: Apply and reverse the two-state completion behavior")]
    public void subtask_1_1_TC06_MarksCompleteAndReopensWithoutChangingIdentityOrTitle()
    {
        var contract = TaskDomainContract.Resolve();
        var task = contract.Create("Keep these values");
        var identity = contract.GetIdentity(task);

        contract.MarkComplete(task);

        Assert.True(contract.IsCompleted(task));
        Assert.Equal(identity, contract.GetIdentity(task));
        Assert.Equal("Keep these values", contract.GetTitle(task));

        contract.MarkIncomplete(task);

        Assert.False(contract.IsCompleted(task));
        Assert.Equal(identity, contract.GetIdentity(task));
        Assert.Equal("Keep these values", contract.GetTitle(task));
    }

    [Fact(DisplayName = "subtask-1-1-TC07: Delete the task through its domain representation")]
    public void subtask_1_1_TC07_SoftDeletesTheTaskWhileRetainingItsObservableDomainState()
    {
        var contract = TaskDomainContract.Resolve();
        var task = contract.Create("Delete me");
        contract.MarkComplete(task);
        var identity = contract.GetIdentity(task);

        contract.Delete(task);

        Assert.False(contract.IsActive(task));
        Assert.Equal(identity, contract.GetIdentity(task));
        Assert.Equal("Delete me", contract.GetTitle(task));
        Assert.True(contract.IsCompleted(task));
    }

    private sealed class TaskDomainContract(Type taskType, MethodInfo createMethod)
    {
        private static readonly string[] TaskTypeNames = ["TaskItem", "Task", "TaskEntity"];

        public static TaskDomainContract Resolve()
        {
            var assembly = typeof(ISoftDelete).Assembly;
            var taskType = assembly.GetTypes().SingleOrDefault(type =>
                type.Namespace == "Backend.Domain.Tasks" && TaskTypeNames.Contains(type.Name));
            Assert.NotNull(taskType);

            var createMethod = taskType!.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .SingleOrDefault(method => method.Name == "Create"
                    && method.ReturnType == taskType
                    && method.GetParameters() is [{ ParameterType: var parameterType }]
                    && parameterType == typeof(string));
            Assert.NotNull(createMethod);

            return new TaskDomainContract(taskType, createMethod!);
        }

        public object Create(string title) => Invoke(null, createMethod, title)!;

        public string GetTitle(object task) => GetRequiredProperty<string>(task, "Title");

        public Guid GetIdentity(object task)
        {
            var identity = GetRequiredProperty<object>(task, "Id", "TaskId");
            if (identity is Guid guid)
                return guid;

            var value = identity.GetType().GetProperty("Value", BindingFlags.Public | BindingFlags.Instance)?.GetValue(identity);
            Assert.IsType<Guid>(value);
            return (Guid)value!;
        }

        public bool IsCompleted(object task) => GetRequiredProperty<bool>(task, "IsCompleted");

        public bool IsActive(object task) => Assert.IsAssignableFrom<ISoftDelete>(task).IsActive;

        public void EditTitle(object task, string title) => InvokeRequiredInstanceMethod(task, ["EditTitle", "UpdateTitle", "Rename"], title);

        public void MarkComplete(object task) => InvokeRequiredInstanceMethod(task, ["MarkComplete", "Complete"]);

        public void MarkIncomplete(object task) => InvokeRequiredInstanceMethod(task, ["MarkIncomplete", "Reopen", "MarkIncomplete", "Uncomplete"]);

        public void Delete(object task) => InvokeRequiredInstanceMethod(task, ["Delete", "Deactivate"]);

        private T GetRequiredProperty<T>(object task, params string[] propertyNames)
        {
            var property = propertyNames.Select(name => taskType.GetProperty(name, BindingFlags.Public | BindingFlags.Instance))
                .FirstOrDefault(candidate => candidate is not null);
            Assert.NotNull(property);
            return Assert.IsAssignableFrom<T>(property!.GetValue(task));
        }

        private void InvokeRequiredInstanceMethod(object task, string[] methodNames, params object?[] arguments)
        {
            var method = methodNames.Select(name => taskType.GetMethod(name, BindingFlags.Public | BindingFlags.Instance, null, arguments.Select(argument => argument?.GetType() ?? typeof(string)).ToArray(), null))
                .FirstOrDefault(candidate => candidate is not null);
            Assert.NotNull(method);
            Invoke(task, method!, arguments);
        }

        private static object? Invoke(object? target, MethodInfo method, params object?[] arguments)
        {
            try
            {
                return method.Invoke(target, arguments);
            }
            catch (TargetInvocationException exception) when (exception.InnerException is not null)
            {
                ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
                throw;
            }
        }
    }
}
