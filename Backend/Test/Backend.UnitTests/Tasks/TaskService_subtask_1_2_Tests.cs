using System.Collections;
using System.Reflection;
using System.Runtime.ExceptionServices;

namespace Backend.UnitTests.Tasks;

public sealed class TaskServiceTests
{
    [Fact(DisplayName = "subtask-1-2-TC-01: creating a task generates an incomplete task with a non-empty ID")]
    public async Task CreateAsync_WithValidTitle_ReturnsNewIncompleteTask()
    {
        // subtask-1-2-TC-01
        var service = CreateService();

        var task = await CreateAsync(service, "Submit expense report");

        Assert.NotEqual(Guid.Empty, GetProperty<Guid>(task, "Id"));
        Assert.Equal("Submit expense report", GetProperty<string>(task, "Title"));
        Assert.False(GetProperty<bool>(task, "Completed"));
    }

    [Fact(DisplayName = "subtask-1-2-TC-02: listing exposes tasks created by the same service instance")]
    public async Task ListAsync_AfterCreates_ReturnsTheOwnedTaskCollection()
    {
        // subtask-1-2-TC-02
        var service = CreateService();
        var first = await CreateAsync(service, "Buy groceries");
        var second = await CreateAsync(service, "Book dentist appointment");

        var tasks = await ListAsync(service);

        Assert.Collection(tasks,
            task => AssertTask(task, GetProperty<Guid>(first, "Id"), "Buy groceries", completed: false),
            task => AssertTask(task, GetProperty<Guid>(second, "Id"), "Book dentist appointment", completed: false));
    }

    [Fact(DisplayName = "subtask-1-2-TC-03: rename and completion update only the identified task")]
    public async Task RenameAndCompleteAsync_ForExistingTask_UpdateOnlyThatTask()
    {
        // subtask-1-2-TC-03
        var service = CreateService();
        var taskToUpdate = await CreateAsync(service, "Draft proposal");
        var unrelatedTask = await CreateAsync(service, "Pay utility bill");
        var taskId = GetProperty<Guid>(taskToUpdate, "Id");

        Assert.True(await RenameAsync(service, taskId, "Send proposal"));
        Assert.True(await CompleteAsync(service, taskId));

        var tasks = await ListAsync(service);
        Assert.Collection(tasks,
            task => AssertTask(task, taskId, "Send proposal", completed: true),
            task => AssertTask(task, GetProperty<Guid>(unrelatedTask, "Id"), "Pay utility bill", completed: false));
    }

    [Fact(DisplayName = "subtask-1-2-TC-04: deleting an existing task removes it from the collection")]
    public async Task DeleteAsync_ForExistingTask_RemovesItFromList()
    {
        // subtask-1-2-TC-04
        var service = CreateService();
        var task = await CreateAsync(service, "Archive receipts");
        var taskId = GetProperty<Guid>(task, "Id");

        Assert.True(await DeleteAsync(service, taskId));

        Assert.DoesNotContain(await ListAsync(service), item => GetProperty<Guid>(item, "Id") == taskId);
    }

    [Fact(DisplayName = "subtask-1-2-TC-05: unknown IDs report explicit mutation failure")]
    public async Task Mutations_ForUnknownTaskId_ReturnFalse()
    {
        // subtask-1-2-TC-05
        var service = CreateService();
        var unknownId = Guid.NewGuid();

        Assert.False(await CompleteAsync(service, unknownId));
        Assert.False(await RenameAsync(service, unknownId, "This must not be created"));
        Assert.False(await DeleteAsync(service, unknownId));
    }

    [Fact(DisplayName = "subtask-1-2-TC-06: empty and whitespace titles are rejected without mutation")]
    public async Task CreateAndRenameAsync_WithBlankTitles_RejectWithoutChangingCollection()
    {
        // subtask-1-2-TC-06
        var service = CreateService();
        var existingTask = await CreateAsync(service, "Keep this title");
        var existingId = GetProperty<Guid>(existingTask, "Id");

        foreach (var blankTitle in new[] { string.Empty, "   " })
        {
            await Assert.ThrowsAsync<ArgumentException>(() => CreateAsync(service, blankTitle));
            await Assert.ThrowsAsync<ArgumentException>(() => RenameAsync(service, existingId, blankTitle));
        }

        var tasks = await ListAsync(service);
        var task = Assert.Single(tasks);
        AssertTask(task, existingId, "Keep this title", completed: false);
    }

    private static object CreateService()
    {
        var assembly = Assembly.Load("Backend.Infrastructure");
        var serviceType = assembly.GetType("Backend.Infrastructure.Services.InMemoryTaskService")
            ?? throw new InvalidOperationException(
                "Expected public in-memory task service Backend.Infrastructure.Services.InMemoryTaskService was not found.");

        return Activator.CreateInstance(serviceType)
            ?? throw new InvalidOperationException("InMemoryTaskService must have a public parameterless constructor.");
    }

    private static async Task<object> CreateAsync(object service, string title) =>
        await InvokeAsync(service, "CreateAsync", title, CancellationToken.None)
        ?? throw new InvalidOperationException("CreateAsync returned null.");

    private static async Task<IReadOnlyList<object>> ListAsync(object service)
    {
        var result = await InvokeAsync(service, "ListAsync", CancellationToken.None);
        return ((IEnumerable)(result ?? throw new InvalidOperationException("ListAsync returned null."))).Cast<object>().ToList();
    }

    private static async Task<bool> RenameAsync(object service, Guid id, string title) =>
        Assert.IsType<bool>(await InvokeAsync(service, "RenameAsync", id, title, CancellationToken.None));

    private static async Task<bool> CompleteAsync(object service, Guid id) =>
        Assert.IsType<bool>(await InvokeAsync(service, "CompleteAsync", id, CancellationToken.None));

    private static async Task<bool> DeleteAsync(object service, Guid id) =>
        Assert.IsType<bool>(await InvokeAsync(service, "DeleteAsync", id, CancellationToken.None));

    private static async Task<object?> InvokeAsync(object service, string methodName, params object[] arguments)
    {
        var method = service.GetType().GetMethod(methodName, arguments.Select(argument => argument.GetType()).ToArray())
            ?? throw new InvalidOperationException($"InMemoryTaskService must expose {methodName} with the expected arguments.");

        try
        {
            var invocation = method.Invoke(service, arguments)
                ?? throw new InvalidOperationException($"{methodName} returned null instead of a Task.");
            var operation = Assert.IsAssignableFrom<Task>(invocation);
            await operation;
            return operation.GetType().GetProperty("Result")?.GetValue(operation);
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }
    }

    private static void AssertTask(object task, Guid expectedId, string expectedTitle, bool completed)
    {
        Assert.Equal(expectedId, GetProperty<Guid>(task, "Id"));
        Assert.Equal(expectedTitle, GetProperty<string>(task, "Title"));
        Assert.Equal(completed, GetProperty<bool>(task, "Completed"));
    }

    private static T GetProperty<T>(object task, string propertyName)
    {
        var property = task.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public)
            ?? throw new InvalidOperationException($"Task item must expose public property '{propertyName}'.");

        return Assert.IsType<T>(property.GetValue(task));
    }
}
