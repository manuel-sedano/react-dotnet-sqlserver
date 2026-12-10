using System.Reflection;

namespace Backend.UnitTests.Tareas;

/// <summary>
/// Packaging checks for the standalone backend unit-test target.
/// </summary>
public sealed class TestSuitePackaging_subtask_10_2
{
    [Fact(DisplayName = "task-10-2-01")]
    public void UnitTestAssembly_DoesNotReferenceTheCategorizedSqlIntegrationTestAssembly()
    {
        var referencedAssemblyNames = typeof(TestSuitePackaging_subtask_10_2)
            .Assembly
            .GetReferencedAssemblies()
            .Select(assemblyName => assemblyName.Name);

        Assert.DoesNotContain("Backend.IntegrationTests", referencedAssemblyNames);
    }
}
