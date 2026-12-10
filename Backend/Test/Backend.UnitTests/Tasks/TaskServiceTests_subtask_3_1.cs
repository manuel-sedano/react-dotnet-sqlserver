using System.Collections;
using System.Reflection;

namespace Backend.UnitTests.Tasks;

public sealed class TaskServiceTests_subtask_3_1
{
    [Fact(DisplayName = "subtask-3-1-T01: List on a new service returns an independent empty snapshot")]
    public async System.Threading.Tasks.Task ListOnNewServiceReturnsAnIndependentEmptySnapshot()
    {
        var service = CreateService();

        var snapshot = await ListRawAsync(service);

        Assert.NotNull(snapshot);
        Assert.Empty((IEnumerable)snapshot);
        Assert.IsAssignableFrom<IList>(snapshot);
    }

    [Fact(DisplayName = "subtask-3-1-T02: List returns values of all newly added tasks")]
    public async System.Threading.Tasks.Task ListAfterAddingTasksReturnsTheirInitialValues()
    {
        var service = CreateService();
        var titles = new[] { "first task", "second task", "third task" };
        foreach (var title in titles)
        {
            await AddAsync(service, title);
        }

        var listedTasks = await ListAsync(service);

        Assert.Equal(titles.Length, listedTasks.Count);
        for (var index = 0; index < titles.Length; index++)
        {
            Assert.False(string.IsNullOrWhiteSpace(ReadProperty(listedTasks[index], "Id")?.ToString()));
            Assert.Equal(titles[index], ReadProperty(listedTasks[index], "Title"));
            Assert.False(Assert.IsType<bool>(ReadProperty(listedTasks[index], "Completed")));
        }
    }

    [Fact(DisplayName = "subtask-3-1-T03: Mutating a returned collection does not change stored order or contents")]
    public async System.Threading.Tasks.Task MutatingReturnedCollectionDoesNotChangeTheStoredTasks()
    {
        var service = CreateService();
        var titles = new[] { "first task", "second task", "third task" };
        foreach (var title in titles)
        {
            await AddAsync(service, title);
        }

        var snapshot = Assert.IsAssignableFrom<IList>(await ListRawAsync(service));
        var removedTask = snapshot[0];
        snapshot.RemoveAt(0);
        snapshot.Add(removedTask);
        (snapshot[0], snapshot[1]) = (snapshot[1], snapshot[0]);

        var subsequentSnapshot = await ListAsync(service);

        Assert.Equal(titles, subsequentSnapshot.Select(task => ReadProperty(task, "Title")));
    }

    [Fact(DisplayName = "subtask-3-1-T04: Mutating a returned task does not change stored task state")]
    public async System.Threading.Tasks.Task MutatingReturnedTaskDoesNotChangeTheStoredTask()
    {
        var service = CreateService();
        await AddAsync(service, "original title");
        var returnedTask = Assert.Single(await ListAsync(service));
        var taskType = returnedTask.GetType();
        var title = taskType.GetProperty("Title")
            ?? throw new Xunit.Sdk.XunitException("Task entries must expose a Title property.");
        var completed = taskType.GetProperty("Completed")
            ?? throw new Xunit.Sdk.XunitException("Task entries must expose a Completed property.");

        // An immutable task entry is also a valid non-aliasing snapshot. Otherwise mutate every
        // writable state property and verify that the service's next snapshot is unchanged.
        title.SetMethod?.Invoke(returnedTask, ["changed title"]);
        completed.SetMethod?.Invoke(returnedTask, [true]);

        var subsequentTask = Assert.Single(await ListAsync(service));

        Assert.Equal("original title", ReadProperty(subsequentTask, "Title"));
        Assert.False(Assert.IsType<bool>(ReadProperty(subsequentTask, "Completed")));
    }

    private static object CreateService()
    {
        var serviceType = CandidateAssemblies()
            .SelectMany(assembly => assembly.GetTypes())
            .SingleOrDefault(type => type is { IsClass: true, IsAbstract: false }
                && (type.Name == "InMemoryTaskService" || type.Name == "TaskService"));

        Assert.True(serviceType is not null,
            "Expected an instantiable InMemoryTaskService or TaskService implementation for the in-memory task contract.");

        return Activator.CreateInstance(serviceType!)
            ?? throw new Xunit.Sdk.XunitException("The in-memory task service must have a public parameterless constructor.");
    }

    private static async System.Threading.Tasks.Task AddAsync(object service, string title)
    {
        var method = service.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public)
            .SingleOrDefault(candidate => candidate.Name is "Add" or "AddTask" or "Create" or "CreateTask"
                && candidate.GetParameters() is [{ ParameterType: var parameterType }]
                && parameterType == typeof(string));

        Assert.True(method is not null,
            "Expected the in-memory task service to expose Add, AddTask, Create, or CreateTask with one string title argument.");
        await AwaitResultAsync(method!.Invoke(service, [title]));
    }

    private static async System.Threading.Tasks.Task<List<object>> ListAsync(object service)
    {
        var result = await ListRawAsync(service);
        return ((IEnumerable)result).Cast<object>().ToList();
    }

    private static async System.Threading.Tasks.Task<object> ListRawAsync(object service)
    {
        var method = service.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public)
            .SingleOrDefault(candidate => candidate.Name is "List" or "ListTasks"
                && candidate.GetParameters().Length == 0);

        Assert.True(method is not null, "Expected the in-memory task service to expose a parameterless List or ListTasks method.");
        var result = await AwaitResultAsync(method!.Invoke(service, null));
        Assert.NotNull(result);
        Assert.IsAssignableFrom<IEnumerable>(result);
        return result!;
    }

    private static async System.Threading.Tasks.Task<object?> AwaitResultAsync(object? result)
    {
        if (result is System.Threading.Tasks.Task task)
        {
            await task;
            return task.GetType().GetProperty("Result")?.GetValue(task);
        }

        var asTask = result?.GetType().GetMethod("AsTask", Type.EmptyTypes);
        if (asTask?.Invoke(result, null) is System.Threading.Tasks.Task valueTask)
        {
            await valueTask;
            return valueTask.GetType().GetProperty("Result")?.GetValue(valueTask);
        }

        return result;
    }

    private static object? ReadProperty(object task, string name) => task.GetType().GetProperty(name)?.GetValue(task);

    private static IEnumerable<Assembly> CandidateAssemblies()
    {
        var assemblies = AppDomain.CurrentDomain.GetAssemblies().ToList();
        foreach (var name in new[] { "Backend.Application", "Backend.Domain", "Backend.Infrastructure" })
        {
            try
            {
                var assembly = Assembly.Load(name);
                if (!assemblies.Contains(assembly))
                {
                    assemblies.Add(assembly);
                }
            }
            catch (FileNotFoundException)
            {
                // The task service may be placed in any project referenced by the unit-test project.
            }
        }

        return assemblies;
    }
}
