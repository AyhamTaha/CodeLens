using CodeLens.Core.Checking;
using CodeLens.Core.Compilation;
using CodeLens.Core.Debugging;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;
using CodeLens.Web.Library;
using CodeLens.Web.Services;

namespace CodeLens.Web.Tests.Library;

/// <summary>Every program the application offers is run here, so none can promise what it does not do.</summary>
public sealed class LibraryTests
{
    public static TheoryData<string> ExampleIds => new(CodeExamples.All.Select(example => example.Id));

    /// <summary>Everything that is checked: the exercises and the challenges.</summary>
    private static IEnumerable<Exercise> Tasks => Exercises.All.Concat(Challenges.All);

    public static TheoryData<string> ExerciseIds => new(Tasks.Select(exercise => exercise.Id));

    private static CodeExample Example(string id) => CodeExamples.All.Single(example => example.Id == id);

    private static Exercise ExerciseById(string id) => Tasks.Single(exercise => exercise.Id == id);

    private static ExecutionState Run(string source, IReadOnlyList<string> inputs,
        Action<DebugSession>? afterStep = null)
    {
        var compiled = Compiler.Compile(source);
        Assert.Empty(compiled.Diagnostics);

        var session = new DebugSession(compiled.Program!, ExecutionLimits.Default);
        var used = 0;
        while (session.CanStepForward || (session.CanSubmitInput && used < inputs.Count))
        {
            if (session.CanSubmitInput)
            {
                session.SubmitInput(inputs[used++]);
                Assert.Null(session.Current.Pending?.Rejection);
            }
            else
            {
                session.StepForward();
            }

            afterStep?.Invoke(session);
        }

        // A program that runs to its end must have used every sample input.
        if (session.Current.Status == ExecutionStatus.Completed)
        {
            Assert.Equal(inputs.Count, used);
        }

        return session.Current;
    }

    [Fact]
    public void Entries_HaveUniqueIds()
    {
        var ids = CodeExamples.All.Select(e => e.Id).Concat(Tasks.Select(e => e.Id)).ToList();

        Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    [Fact]
    public void Examples_CoverEveryTopicOfTheCourse()
    {
        var topics = CodeExamples.All.Select(example => example.Topic).Distinct();

        Assert.Equal(
            ["Variables", "Arithmetic", "Input and output", "Decisions", "Loops", "Arrays", "Methods", "References",
                "Errors"],
            topics);
    }

    [Fact]
    public void Examples_OfArrays_IncludeCountingSearchingReversingAndSorting() =>
        Assert.Equal(
            ["largest", "average", "counting", "searching", "reversing", "sorting", "rows", "times-table"],
            CodeExamples.All.Where(example => example.Topic == "Arrays").Select(example => example.Id));

    [Fact]
    public void Exercises_OfArrays_IncludeCountingSearchingReversingAndSorting() =>
        Assert.Equal(
            ["smallest", "backwards", "count-passing", "find-position", "reverse-array", "sort-five", "row-totals",
                "diagonal"],
            Exercises.All.Where(exercise => exercise.Topic == "Arrays").Select(exercise => exercise.Id));

    /// <summary>The usual wrong turns of each task must be caught, or the check teaches nothing.</summary>
    [Theory]
    [InlineData("count-passing", "marks[i] >= 60", "marks[i] > 60")]
    [InlineData("find-position", "break;", "")]
    [InlineData("reverse-array", "i < values.length / 2", "i < values.length")]
    [InlineData("sort-five", "pass < a.length - 1", "pass < 1")]
    [InlineData("row-totals", "for (int x : row)", "for (int x : grid[0])")]
    [InlineData("diagonal", "grid[i][i]", "grid[0][i]")]
    public void Exercise_ACommonMistake_DoesNotPass(string id, string right, string wrong)
    {
        var exercise = ExerciseById(id);
        Assert.Contains(right, exercise.Solution);

        var report = Check(exercise.Solution.Replace(right, wrong), exercise);

        Assert.Empty(report.CompileErrors);
        Assert.False(report.Passed);
    }

    [Theory]
    [MemberData(nameof(ExampleIds))]
    public void Example_DoesWhatItPromises(string id)
    {
        var example = Example(id);

        var state = Run(example.Source, example.SampleInputs);

        Assert.Equal(example.ExpectedError, state.Error?.Code);
        Assert.Equal(
            example.ExpectedError is null ? ExecutionStatus.Completed : ExecutionStatus.Faulted, state.Status);
        Assert.Equal(example.ExpectedOutput, state.OutputText);
    }

    public static TheoryData<string> ProgramIds =>
        new(CodeExamples.All.Select(e => e.Id).Concat(Tasks.Select(e => e.Id)));

    [Theory]
    [MemberData(nameof(ProgramIds))]
    public void EveryCalculationShown_EndsInTheValueTheEngineGot(string id)
    {
        var entry = CodeExamples.All.Cast<LibraryEntry>().Concat(Tasks).Single(e => e.Id == id);
        var source = entry is Exercise exercise ? exercise.Solution : entry.Source;

        Run(source, entry.SampleInputs, session =>
        {
            var calculations = session.Calculations;
            var views = CalculationDescriber.Describe(calculations, session.Current);
            foreach (var (calculation, view) in calculations.Zip(views))
            {
                if (calculation.Result is { } result)
                {
                    // The last line is the result, or what it became when it was stored.
                    var shown = ExpressionWriter.TextOf(result);
                    Assert.True(view.Lines[^1] == shown || view.Lines.Count > 1 && view.Lines[^2] == shown,
                        $"{string.Join(" | ", view.Lines)} should reach {shown}");
                }
            }
        });
    }

    private static CheckReport Check(string source, Exercise exercise) =>
        SolutionChecker.Check(source, exercise.Cases, ExecutionLimits.Default);

    [Theory]
    [MemberData(nameof(ExerciseIds))]
    public void Exercise_SolutionPassesEveryCase(string id)
    {
        var exercise = ExerciseById(id);

        var report = Check(exercise.Solution, exercise);

        Assert.Empty(report.CompileErrors);
        Assert.All(report.Cases, result => Assert.True(result.Outcome == CaseOutcome.Passed,
            $"{string.Join(", ", result.Case.Inputs)}: {result.Output}{result.Error?.Message}"));
    }

    /// <summary>The first case is the one shown with the task, so it must run as the task says.</summary>
    [Theory]
    [MemberData(nameof(ExerciseIds))]
    public void Exercise_SampleRunOfTheSolutionIsWhatTheTaskShows(string id)
    {
        var exercise = ExerciseById(id);

        var state = Run(exercise.Solution, exercise.SampleInputs);

        Assert.Equal(ExecutionStatus.Completed, state.Status);
        Assert.Equal(exercise.ExpectedOutput, state.OutputText);
    }

    [Theory]
    [MemberData(nameof(ExerciseIds))]
    public void Exercise_StarterRunsButDoesNotPass(string id)
    {
        var exercise = ExerciseById(id);

        var report = Check(exercise.Source, exercise);

        Assert.Empty(report.CompileErrors);
        Assert.False(report.Passed);
    }

    /// <summary>Printing the shown answer without working it out must not be enough.</summary>
    [Theory]
    [MemberData(nameof(ExerciseIds))]
    public void Exercise_HasCasesWithDifferentAnswers(string id)
    {
        var exercise = ExerciseById(id);

        Assert.True(exercise.Cases.Length >= 3);
        Assert.True(exercise.Cases.Select(test => test.ExpectedOutput).Distinct().Count() >= 2);
    }

    [Fact]
    public void EndlessLoopExercise_IsStoppedByTheStepLimit()
    {
        var exercise = ExerciseById("fix-the-loop");

        var state = Run(exercise.Source, exercise.SampleInputs);

        Assert.Equal(DiagnosticCodes.StepLimitReached, state.Error!.Code);
    }

    [Fact]
    public void InputExample_ClaimAboutParentheses_IsTrue()
    {
        var example = Example("input");
        var without = example.Source.Replace("(age + 1)", "age + 1");

        var state = Run(without, example.SampleInputs);

        Assert.Contains("Sam will be 191 next year.", state.OutputText);
    }

    [Fact]
    public void GuideSamples_AllRunToTheEnd()
    {
        var samples = GuideContent.Sections.Where(section => section.Code is not null).ToList();
        Assert.NotEmpty(samples);

        foreach (var section in samples)
        {
            var state = Run(section.Code!, section.SampleInputs);

            Assert.True(state.Status == ExecutionStatus.Completed, $"{section.Title}: {state.Error?.Message}");
        }
    }
}
