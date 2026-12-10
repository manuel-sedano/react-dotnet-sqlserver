using System.Collections;
using System.Reflection;

namespace Backend.UnitTests.Tasks;

public sealed class TaskListTests_subtask_3_2
{
    [Fact(DisplayName = "subtask-3-2-01: A newly constructed in-memory task service lists no tasks")]
    public async System.Threading.Tasks.Task NewlyConstructedServiceListsAnEmptyCollection()
    {
        var service = CreateService();

        var listedTasks = await ListAsync(service);

        Assert.NotNull(listedTasks);
        Assert.Empty(listedTasks);
        Assert.True(listedTasks.Count == 0);
    }

    [Fact(DisplayName = "subtask-3-2-02: Listing after N additions returns N tasks")]
    public async System.Threading.Tasks.Task ListingAfterAddingNTasksHasCountN()
    {
        var service = CreateService();
        var titles = new[] { "prepare report", "review pull request", "send update", "plan sprint" };
        foreach (var title in titles)
        {
            await AddAsync(service, title);
        }

        var listedTasks = await ListAsync(service);

        Assert.Equal(titles.Length, listedTasks.Count);
    }

    [Fact(DisplayName = "subtask-3-2-03: Listing preserves insertion order and initial task values")]
    public async System.Threading.Tasks.Task ListingPreservesInsertionOrderAndInitialTaskValues()
    {
        var service = CreateService();
        var titles = new[] { "first entered", "second entered", "third entered" };
        foreach (var title in titles)
        {
            await AddAsync(service, title);
        }

        var listedTasks = await ListAsync(service);

        Assert.Equal(titles, listedTasks.Select(task => ReadProperty(task, "Title")));
        Assert.All(listedTasks, task =>
        {
            Assert.False(string.IsNullOrWhiteSpace(ReadProperty(task, "Id")?.ToString()));
            Assert.False(Assert.IsType<bool>(ReadProperty(task, "Completed")));
        });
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
        var method = service.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public)
            .SingleOrDefault(candidate => candidate.Name is "List" or "ListTasks"
                && candidate.GetParameters().Length == 0);

        Assert.True(method is not null, "Expected the in-memory task service to expose a parameterless List or ListTasks method.");
        var result = await AwaitResultAsync(method!.Invoke(service, null));
        Assert.NotNull(result);
        Assert.IsAssignableFrom<IEnumerable>(result);
        return ((IEnumerable)result!).Cast<object>().ToList();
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
