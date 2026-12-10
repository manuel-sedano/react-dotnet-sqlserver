namespace Backend.UnitTests.Tareas;

public sealed class TareaServiceTests_subtask_10_1
{
    [Fact(DisplayName = "subtask-10-1-placement")]
    public void TaskServiceTestsArePackagedInTheStandaloneUnitTestAssembly()
    {
        var testAssembly = typeof(TareaServiceTests_subtask_10_1).Assembly;

        Assert.Equal("Backend.UnitTests", testAssembly.GetName().Name);
        Assert.Equal("Backend.UnitTests.Tareas", typeof(TareaServiceTests_subtask_10_1).Namespace);
    }
}
