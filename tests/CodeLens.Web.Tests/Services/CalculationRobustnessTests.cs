using CodeLens.Core.Debugging;
using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Java;
using CodeLens.Web.Services;

namespace CodeLens.Web.Tests.Services;

public sealed class CalculationRobustnessTests
{
    /// <summary>Whatever a random program does, each of its steps can be written out.</summary>
    [Fact]
    public void RandomPrograms_CanAlwaysBeExplained()
    {
        var random = new Random(7);
        var explained = 0;

        for (var run = 0; run < 1500; run++)
        {
            var compiled = Wrapped.Compile(RandomSource.Statements(random, most: 5));
            if (compiled.Program is null)
            {
                continue;
            }

            var session = new DebugSession(compiled.Program, ExecutionLimits.Default);
            for (var action = 0; action < 150 && (session.CanStepForward || session.CanSubmitInput); action++)
            {
                if (session.CanSubmitInput)
                {
                    session.SubmitInput("1");
                }
                else
                {
                    session.StepForward();
                }

                explained += CalculationDescriber.Describe(session.Calculations, session.Current).Count;
            }
        }

        Assert.True(explained > 1000, $"Only {explained} calculations were written.");
    }
}
