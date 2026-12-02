using CodeLens.Core.Execution;

namespace CodeLens.Core.Tests;

public sealed class ArchitectureTests
{
    [Fact]
    public void Core_ReferencedAssemblies_ContainNoUiFrameworks()
    {
        var references = typeof(ExecutionLimits).Assembly
            .GetReferencedAssemblies()
            .Select(assembly => assembly.Name ?? string.Empty);

        Assert.DoesNotContain(references, name =>
            name.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal) ||
            name.StartsWith("Microsoft.JSInterop", StringComparison.Ordinal));
    }
}
