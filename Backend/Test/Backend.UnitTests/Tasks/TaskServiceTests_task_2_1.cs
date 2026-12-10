using System.Collections;
using System.Reflection;
using Xunit.Sdk;

namespace Backend.UnitTests.Tasks;

/// <summary>
/// Contract tests for the in-memory task service introduced by subtask-2-1.
/// The implementation type is resolved at runtime so these tests remain focused on
/// the service contract rather than an application-layer placement decision.
/// </summary>
public sealed class TaskServiceTests
{
    [Fact]
    [Trait("TestId", "task-2-1-01")]
    public async Task task_2_1_01_CreateWithNormalTitleReturnsAnIncompleteTask()
    {
        var task = await CreateAsync(CreateService(), "Buy groceries");

        Assert.False(string.IsNullOrWhiteSpace(GetStringProperty(task, "Id")));
        Assert.Equal("Buy groceries", GetStringProperty(task, "Title"));
        Assert.False(GetBooleanProperty(task, "Completed"));
    }

    [Fact]
    [Trait("TestId", "task-2-1-02")]
    public async Task task_2_1_02_EachCreateGeneratesADistinctId()
    {
        var service = CreateService();
        var first = await CreateAsync(service, "First task");
        var second = await CreateAsync(service, "Second task");

        var firstId = GetStringProperty(first, "Id");
        var secondId = GetStringProperty(second, "Id");
        Assert.False(string.IsNullOrWhiteSpace(firstId));
        Assert.False(string.IsNullOrWhiteSpace(secondId));
        Assert.NotEqual(firstId, secondId);
        Assert.Equal("First task", GetStringProperty(first, "Title"));
        Assert.False(GetBooleanProperty(first, "Completed"));
        Assert.Equal("Second task", GetStringProperty(second, "Title"));
        Assert.False(GetBooleanProperty(second, "Completed"));
    }

    [Fact]
    [Trait("TestId", "task-2-1-03")]
    public async Task task_2_1_03_CreateStoresTheReturnedTaskExactlyOnce()
    {
        var service = CreateService();
        var created = await CreateAsync(service, "Persisted in memory");

        var storedTasks = await ListAsync(service);
        var matchingTasks = storedTasks.Where(task => GetStringProperty(task, "Id") == GetStringProperty(created, "Id")).ToList();

        var stored = Assert.Single(matchingTasks);
        Assert.Equal(GetStringProperty(created, "Id"), GetStringProperty(stored, "Id"));
        Assert.Equal("Persisted in memory", GetStringProperty(stored, "Title"));
        Assert.False(GetBooleanProperty(stored, "Completed"));
    }

    [Fact]
    [Trait("TestId", "task-2-1-04")]
    public async Task task_2_1_04_CreateRejectsEmptyAndWhitespaceTitlesWithoutStoringTasks()
    {
        var service = CreateService();
        var countBefore = (await ListAsync(service)).Count;

        await Assert.ThrowsAnyAsync<Exception>(() => CreateAsync(service, string.Empty));
        await Assert.ThrowsAnyAsync<Exception>(() => CreateAsync(service, "   "));

        Assert.Equal(countBefore, (await ListAsync(service)).Count);
    }

    private static object CreateService()
    {
        var serviceType = AppDomain.CurrentDomain.GetAssemblies()
            .Where(assembly => assembly.GetName().Name?.StartsWith("Backend.", StringComparison.Ordinal) == true)
            .SelectMany(GetLoadableTypes)
            .SingleOrDefault(type => !type.IsAbstract
                && type.Name is "TaskService" or "InMemoryTaskService"
                && type.GetConstructor(Type.EmptyTypes) is not null
                && FindCreateMethod(type) is not null);

        if (serviceType is null)
        {
            throw new XunitException("No public parameterless TaskService or InMemoryTaskService with Create(string) or CreateAsync(string) was found.");
        }

        return Activator.CreateInstance(serviceType)!;
    }

    private static async Task<object> CreateAsync(object service, string title)
    {
        var method = FindCreateMethod(service.GetType())
            ?? throw new XunitException("The task service must expose Create(string) or CreateAsync(string).");
        try
        {
            return await AwaitResultAsync(method.Invoke(service, [title]));
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            throw exception.InnerException;
        }
    }

    private static MethodInfo? FindCreateMethod(Type type) => type.GetMethods(BindingFlags.Instance | BindingFlags.Public)
        .SingleOrDefault(method => method.Name is "Create" or "CreateAsync"
            && method.GetParameters() is [var parameter]
            && parameter.ParameterType == typeof(string));

    private static async Task<IReadOnlyList<object>> ListAsync(object service)
    {
        var type = service.GetType();
        var method = type.GetMethods(BindingFlags.Instance | BindingFlags.Public)
            .SingleOrDefault(candidate => candidate.Name is "List" or "ListAsync" or "GetAll" or "GetAllAsync" && candidate.GetParameters().Length == 0);
        object? value;
        if (method is not null)
        {
            value = await AwaitResultAsync(method.Invoke(service, null));
        }
        else
        {
            var property = type.GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .SingleOrDefault(candidate => candidate.Name is "Tasks" or "Items");
            value = property?.GetValue(service);
        }

        if (value is not IEnumerable values || value is string)
        {
            throw new XunitException("The task service must expose observable task state through List/GetAll or a Tasks property.");
        }

        return values.Cast<object>().ToList();
    }

    private static async Task<object> AwaitResultAsync(object? operation)
    {
        if (operation is null)
        {
            throw new XunitException("The task service operation returned null.");
        }

        if (operation is Task task)
        {
            await task;
            return task.GetType().GetProperty("Result")?.GetValue(task)
                ?? throw new XunitException("The task service operation must return a created task.");
        }

        var asTask = operation.GetType().GetMethod("AsTask", Type.EmptyTypes);
        if (asTask?.Invoke(operation, null) is Task valueTask)
        {
            await valueTask;
            return valueTask.GetType().GetProperty("Result")?.GetValue(valueTask)
                ?? throw new XunitException("The task service operation must return a created task.");
        }

        return operation;
    }

    private static string? GetStringProperty(object task, string name) => GetProperty(task, name) as string;

    private static bool GetBooleanProperty(object task, string name) => GetProperty(task, name) is bool value
        ? value
        : throw new XunitException($"Task property '{name}' must be a Boolean.");

    private static object? GetProperty(object task, string name) => task.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public)?.GetValue(task)
        ?? throw new XunitException($"Task type '{task.GetType().Name}' must expose a non-null '{name}' property.");

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            return exception.Types.Where(type => type is not null)!;
        }
    }
}
