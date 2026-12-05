using CodeLens.Core.Compilation;
using CodeLens.Core.Debugging;
using CodeLens.Core.Execution;
using CodeLens.Core.Tests.Java;

namespace CodeLens.Core.Tests.Execution;

public sealed class RobustnessTests
{
    private static readonly string[] Inputs = ["1", "-3", "0", "99", "abc", "", "2147483647", "true", "2.5"];

    /// <summary>
    /// Thousands of random programs, many of them wrong. None may throw or run forever, and every
    /// problem reported must come with advice.
    /// </summary>
    [Fact]
    public void RandomPrograms_AlwaysEndAndAlwaysAdvise() =>
        Explore(random => RandomSource.Statements(random, most: 6), enough: 500);

    /// <summary>The same for programs with methods, calls inside expressions and shared arrays.</summary>
    [Fact]
    public void RandomProgramsWithMethods_AlwaysEndAndAlwaysAdvise() =>
        Explore(random => RandomSource.Program(random, most: 3), enough: 200);

    private static void Explore(Func<Random, string> generate, int enough)
    {
        var random = new Random(2026);
        var ran = 0;

        for (var run = 0; run < 3000; run++)
        {
            var source = generate(random);

            var compiled = Wrapped.Compile(source);
            Assert.All(compiled.Diagnostics, d => Assert.False(d.Suggestion is null, $"{d.Code} {d.Message}"));
            if (compiled.Program is null)
            {
                continue;
            }

            ran++;
            var session = new DebugSession(compiled.Program, ExecutionLimits.Default);
            var actions = 0;
            while (session.CanStepForward || session.CanSubmitInput)
            {
                if (session.CanSubmitInput)
                {
                    // After a few unfit answers, give one that every reader accepts, or stop.
                    session.SubmitInput(actions % 7 == 6 ? "1" : Inputs[random.Next(Inputs.Length)]);
                    if (session.Current.Pending?.Rejection is { } rejection)
                    {
                        Assert.NotNull(rejection.Suggestion);
                        if (actions > 200)
                        {
                            break;
                        }
                    }
                }
                else
                {
                    session.StepForward();
                }

                Assert.True(++actions < 20_000, source);

                // Repeating a step for its calculations must work from every state.
                _ = session.Calculations;
            }

            if (session.Current.Error is { } error)
            {
                Assert.False(error.Suggestion is null, $"{error.Code} {error.Message}");
            }
        }

        Assert.True(ran > enough, $"Only {ran} programs compiled.");
    }
}
