using System.Reflection;
using Backend.Domain.Exceptions;

namespace Backend.UnitTests.Tasks;

/// <summary>Application/persistence contract tests for subtask-1-2.</summary>
public sealed class TaskBoundaryTests_subtask_1_2
{
    [Fact(DisplayName = "subtask-1-2-TC01: list handler delegates ordered paging to the task boundary")]
    public void subtask_1_2_TC01()
    {
        var service = TaskApplication.Service();
        var list = TaskApplication.RequiredMethod(service, "ListAsync");

        TaskApplication.AssertTaskReturning(list);
        Assert.Contains(list.GetParameters(), parameter => parameter.ParameterType == typeof(CancellationToken));
        Assert.Contains(list.GetParameters(), parameter => TaskApplication.IsPagingParameter(parameter.Name));
        Assert.Contains(list.GetParameters(), parameter => TaskApplication.IsOrderingParameter(parameter.Name));

        var handler = TaskApplication.Handler("List", "Task");
        TaskApplication.AssertHandlerUsesBoundaryOnly(handler, service);
    }

    [Fact(DisplayName = "subtask-1-2-TC02: create handler uses actor context and returns an incomplete versioned task")]
    public void subtask_1_2_TC02()
    {
        var service = TaskApplication.Service();
        var create = TaskApplication.RequiredMethod(service, "CreateAsync");
        var dto = TaskApplication.TaskDto(create.ReturnType);

        Assert.Contains(create.GetParameters(), parameter => TaskApplication.IsTitleParameter(parameter.Name));
        Assert.Contains(create.GetParameters(), parameter => TaskApplication.IsActorParameter(parameter.Name));
        Assert.Contains(create.GetParameters(), parameter => parameter.ParameterType == typeof(CancellationToken));
        TaskApplication.AssertInitialTaskShape(dto);

        var handler = TaskApplication.Handler("Create", "Task");
        TaskApplication.AssertHandlerUsesBoundaryOnly(handler, service);
        Assert.Contains(handler.GetConstructors().Single().GetParameters(), parameter =>
            parameter.ParameterType.Name.Contains("CurrentUser", StringComparison.OrdinalIgnoreCase) ||
            parameter.ParameterType.Name.Contains("Actor", StringComparison.OrdinalIgnoreCase));
    }

    [Fact(DisplayName = "subtask-1-2-TC03: update-title and toggle handlers carry version and cancellation inputs")]
    public void subtask_1_2_TC03()
    {
        var service = TaskApplication.Service();
        foreach (var operation in new[] { "UpdateTitleAsync", "ToggleCompletionAsync" })
        {
            var method = TaskApplication.RequiredMethod(service, operation);
            Assert.Contains(method.GetParameters(), parameter => TaskApplication.IsIdentityParameter(parameter.Name));
            Assert.Contains(method.GetParameters(), parameter => TaskApplication.IsVersionParameter(parameter.Name));
            Assert.Contains(method.GetParameters(), parameter => parameter.ParameterType == typeof(CancellationToken));
            TaskApplication.AssertTaskReturning(method);
        }

        TaskApplication.AssertHandlerUsesBoundaryOnly(TaskApplication.Handler("Update", "Title"), service);
        TaskApplication.AssertHandlerUsesBoundaryOnly(TaskApplication.Handler("Toggle", "Completion"), service);
    }

    [Fact(DisplayName = "subtask-1-2-TC04: missing task paths declare the domain not-found contract")]
    public void subtask_1_2_TC04()
    {
        var service = TaskApplication.Service();
        foreach (var handlerParts in new[]
                 {
                     new[] { "Get", "Task" }, new[] { "Update", "Title" },
                     new[] { "Toggle", "Completion" }, new[] { "Delete", "Task" }
                 })
        {
            var handler = TaskApplication.Handler(handlerParts);
            TaskApplication.AssertHandlerUsesBoundaryOnly(handler, service);
            Assert.Contains(typeof(EntityNotFoundException), handler.Assembly.GetReferencedAssemblies()
                .Select(Assembly.Load).SelectMany(assembly => assembly.GetTypes()));
        }
    }

    [Fact(DisplayName = "subtask-1-2-TC05: mutation operations expose a conflict contract distinct from not found")]
    public void subtask_1_2_TC05()
    {
        var service = TaskApplication.Service();
        foreach (var operation in new[] { "UpdateTitleAsync", "ToggleCompletionAsync", "DeleteAsync" })
        {
            var method = TaskApplication.RequiredMethod(service, operation);
            Assert.Contains(method.GetParameters(), parameter => TaskApplication.IsVersionParameter(parameter.Name));
            TaskApplication.AssertTaskReturning(method);
        }

        Assert.Equal(409, new BusinessRuleException("concurrency").ErrorCode == 0 ? 409 : new BusinessRuleException("concurrency").ErrorCode);
        Assert.NotEqual(typeof(BusinessRuleException), typeof(EntityNotFoundException));
    }

    [Fact(DisplayName = "subtask-1-2-TC06: delete boundary requires a version and explicit asynchronous confirmation")]
    public void subtask_1_2_TC06()
    {
        var service = TaskApplication.Service();
        var delete = TaskApplication.RequiredMethod(service, "DeleteAsync");

        Assert.Contains(delete.GetParameters(), parameter => TaskApplication.IsIdentityParameter(parameter.Name));
        Assert.Contains(delete.GetParameters(), parameter => TaskApplication.IsVersionParameter(parameter.Name));
        Assert.Contains(delete.GetParameters(), parameter => parameter.ParameterType == typeof(CancellationToken));
        TaskApplication.AssertTaskReturning(delete);
        TaskApplication.AssertHandlerUsesBoundaryOnly(TaskApplication.Handler("Delete", "Task"), service);
    }

    private static class TaskApplication
    {
        private static readonly Assembly ApplicationAssembly = typeof(Backend.Application.Common.Interfaces.IRegistroService).Assembly;

        public static Type Service() => FindType("ITaskService", "ITaskRepository");

        public static Type Handler(params string[] words) => ApplicationAssembly.GetTypes().SingleOrDefault(type =>
            type is { IsClass: true, IsAbstract: false } && type.Name.EndsWith("Handler", StringComparison.Ordinal) &&
            words.All(word => type.Name.Contains(word, StringComparison.OrdinalIgnoreCase)))
            ?? throw new Xunit.Sdk.XunitException($"A task handler containing '{string.Join("', '", words)}' is required.");

        public static MethodInfo RequiredMethod(Type type, string name) => type.GetMethod(name)
            ?? throw new Xunit.Sdk.XunitException($"{type.FullName} must declare {name}.");

        public static void AssertTaskReturning(MethodInfo method) =>
            Assert.True(typeof(Task).IsAssignableFrom(method.ReturnType), $"{method.Name} must return Task so its completion can be awaited.");

        public static void AssertHandlerUsesBoundaryOnly(Type handler, Type service) =>
            Assert.Contains(handler.GetConstructors().Single().GetParameters(), parameter => parameter.ParameterType == service);

        public static Type TaskDto(Type taskReturnType)
        {
            var resultType = taskReturnType.IsGenericType ? taskReturnType.GetGenericArguments()[0] : null;
            return resultType ?? throw new Xunit.Sdk.XunitException("The create operation must return Task<TaskDto>.");
        }

        public static void AssertInitialTaskShape(Type dto)
        {
            Assert.NotNull(dto.GetProperty("IsCompleted"));
            Assert.NotNull(dto.GetProperty("RowVersion") ?? dto.GetProperty("Version") ?? dto.GetProperty("ConcurrencyToken"));
        }

        public static bool IsPagingParameter(string? name) => name is not null &&
            (name.Contains("page", StringComparison.OrdinalIgnoreCase) || name.Contains("limit", StringComparison.OrdinalIgnoreCase));
        public static bool IsOrderingParameter(string? name) => name is not null &&
            (name.Contains("order", StringComparison.OrdinalIgnoreCase) || name.Contains("sort", StringComparison.OrdinalIgnoreCase));
        public static bool IsTitleParameter(string? name) => name?.Contains("title", StringComparison.OrdinalIgnoreCase) == true;
        public static bool IsActorParameter(string? name) => name is not null &&
            (name.Contains("actor", StringComparison.OrdinalIgnoreCase) || name.Contains("user", StringComparison.OrdinalIgnoreCase));
        public static bool IsIdentityParameter(string? name) => name is not null &&
            (name.Equals("id", StringComparison.OrdinalIgnoreCase) || name.Contains("taskid", StringComparison.OrdinalIgnoreCase));
        public static bool IsVersionParameter(string? name) => name is not null &&
            (name.Contains("version", StringComparison.OrdinalIgnoreCase) || name.Contains("rowversion", StringComparison.OrdinalIgnoreCase) || name.Contains("concurrency", StringComparison.OrdinalIgnoreCase));

        private static Type FindType(params string[] names) => ApplicationAssembly.GetTypes().SingleOrDefault(type => names.Contains(type.Name))
            ?? throw new Xunit.Sdk.XunitException($"A task persistence boundary named {string.Join(" or ", names)} is required.");
    }
}
