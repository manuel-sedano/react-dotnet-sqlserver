using Backend.Application.Common.Interfaces;
using Backend.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Backend.IntegrationTests.Tasks;

public sealed class TaskPersistenceTests
{
    [Fact(DisplayName = "task-1-3-01: EF task mapping registers durable task fields")]
    public void TaskMappingRegistersDurableFields()
    {
        using var db = CreateContext();

        var entityType = GetTaskEntityType(db);
        entityType.GetTableName().Should().Be("Task");
        entityType.GetSchema().Should().Be("dbo");

        var primaryKey = entityType.FindPrimaryKey();
        primaryKey.Should().NotBeNull();
        primaryKey!.Properties.Should().ContainSingle();
        primaryKey.Properties[0].ValueGenerated.Should().Be(ValueGenerated.OnAdd);

        var title = entityType.FindProperty(nameof(Backend.Domain.Tasks.Task.Title));
        title.Should().NotBeNull();
        title!.IsNullable.Should().BeFalse();
        title.GetMaxLength().Should().NotBeNull();

        entityType.FindProperty(nameof(Backend.Domain.Tasks.Task.IsCompleted))!.IsNullable.Should().BeFalse();
        FindStableOrderProperty(entityType).IsNullable.Should().BeFalse();

        var rowVersion = entityType.FindProperty("RowVersion");
        rowVersion.Should().NotBeNull();
        rowVersion!.IsConcurrencyToken.Should().BeTrue();
        rowVersion.ValueGenerated.Should().Be(ValueGenerated.OnAddOrUpdate);
    }

    [Fact(DisplayName = "task-1-3-02: Task persistence preserves title and completion state")]
    public async Task TaskPersistencePreservesTitleAndCompletionState()
    {
        await using var db = CreateContext();
        var incomplete = Backend.Domain.Tasks.Task.Create("Write persistence tests");
        var complete = Backend.Domain.Tasks.Task.Create("Review persistence tests");
        complete.Complete();

        db.AddRange(incomplete, complete);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var tasks = await CreateTaskService(db).ListAsync(1, 100, "asc", CancellationToken.None);

        tasks.Data.Should().ContainSingle(task =>
            task.Title == "Write persistence tests" && !task.IsCompleted);
        tasks.Data.Should().ContainSingle(task =>
            task.Title == "Review persistence tests" && task.IsCompleted);
    }

    [Fact(DisplayName = "task-1-3-03: Task retrieval is deterministically ordered by stored ordering metadata")]
    public async Task TaskRetrievalIsDeterministicallyOrderedByStoredOrderingMetadata()
    {
        await using var db = CreateContext();
        var entityType = GetTaskEntityType(db);
        var stableOrder = FindStableOrderProperty(entityType);
        var firstInserted = Backend.Domain.Tasks.Task.Create("first tie");
        var secondInserted = Backend.Domain.Tasks.Task.Create("second tie");
        var insertedBeforeBoth = Backend.Domain.Tasks.Task.Create("higher order");

        db.AddRange(insertedBeforeBoth, firstInserted, secondInserted);
        await db.SaveChangesAsync();
        SetProperty(db, insertedBeforeBoth, stableOrder.Name, 20);
        SetProperty(db, firstInserted, stableOrder.Name, 10);
        SetProperty(db, secondInserted, stableOrder.Name, 10);
        await db.SaveChangesAsync();

        var tiedTasksInIdentifierOrder = new[] { firstInserted, secondInserted }
            .OrderBy(task => task.Id.Value)
            .Select(task => task.Title)
            .ToArray();
        db.ChangeTracker.Clear();

        var tasks = await CreateTaskService(db).ListAsync(1, 100, "asc", CancellationToken.None);

        tasks.Data.Select(task => task.Title).Should().Equal(
            tiedTasksInIdentifierOrder.Append("higher order"));
    }

    [Fact(DisplayName = "task-1-3-04: Empty durable store produces an empty task list")]
    public async Task EmptyDurableStoreProducesAnEmptyTaskList()
    {
        await using var db = CreateContext();

        var tasks = await CreateTaskService(db).ListAsync(1, 100, "asc", CancellationToken.None);

        tasks.Data.Should().NotBeNull();
        tasks.Data.Should().BeEmpty();
    }

    [Fact(DisplayName = "task-1-3-05: Mutable task records expose optimistic-concurrency metadata")]
    public void MutableTaskRecordsExposeOptimisticConcurrencyMetadata()
    {
        using var db = CreateContext();

        var rowVersion = GetTaskEntityType(db).FindProperty("RowVersion");

        rowVersion.Should().NotBeNull();
        rowVersion!.IsConcurrencyToken.Should().BeTrue();
        rowVersion.ValueGenerated.Should().Be(ValueGenerated.OnAddOrUpdate);
    }

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;
        return new AppDbContext(options);
    }

    private static IEntityType GetTaskEntityType(AppDbContext db) =>
        db.Model.FindEntityType(typeof(Backend.Domain.Tasks.Task))
            ?? throw new InvalidOperationException("The task entity must be registered in AppDbContext.");

    private static IProperty FindStableOrderProperty(IEntityType entityType)
    {
        var property = new[] { "StableOrder", "SortOrder", "DisplayOrder", "Position", "Order" }
            .Select(entityType.FindProperty)
            .SingleOrDefault(candidate => candidate is not null);
        return property ?? throw new InvalidOperationException(
            "The task mapping must persist explicit stable ordering metadata.");
    }

    private static void SetProperty(AppDbContext db, object entity, string propertyName, int value) =>
        db.Entry(entity).Property(propertyName).CurrentValue = value;

    private static ITaskService CreateTaskService(AppDbContext db)
    {
        var adapterType = typeof(AppDbContext).Assembly.GetType("Backend.Infrastructure.Services.TaskService")
            ?? throw new InvalidOperationException("TaskService must implement the task persistence adapter.");
        return Activator.CreateInstance(adapterType, db) as ITaskService
            ?? throw new InvalidOperationException("TaskService must implement ITaskService.");
    }
}
