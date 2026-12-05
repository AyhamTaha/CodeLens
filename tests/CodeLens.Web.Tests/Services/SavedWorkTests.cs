using CodeLens.Core.Execution;
using CodeLens.Web.Library;
using CodeLens.Web.Models;
using CodeLens.Web.Services;

namespace CodeLens.Web.Tests.Services;

/// <summary>Bringing back what a student was working on before the page was reloaded.</summary>
public sealed class SavedWorkTests
{
    private static WorkspaceController Create() => new(ExecutionLimits.Default);

    private static Exercise EvenOrOdd => Exercises.All.Single(e => e.Id == "even-or-odd");

    [Fact]
    public void Restore_SavedCode_PutsItInTheEditorAndTellsListeners()
    {
        var controller = Create();
        var changes = 0;
        controller.Changed += () => changes++;

        controller.Restore(new SavedWork("class Mine {}", null));

        Assert.Equal("class Mine {}", controller.Source);
        Assert.Null(controller.Lesson);
        Assert.True(controller.HasOwnCode);
        Assert.Equal(1, changes);
    }

    [Fact]
    public void Restore_WithAnExercise_BringsTheLessonBack()
    {
        var controller = Create();

        controller.Restore(new SavedWork("class Mine {}", EvenOrOdd.Id));

        Assert.Same(EvenOrOdd, controller.Lesson);
        Assert.True(controller.HasOwnCode);
    }

    [Fact]
    public void Restore_AnUntouchedExercise_IsNotOwnCode()
    {
        var controller = Create();

        controller.Restore(new SavedWork(EvenOrOdd.Source, EvenOrOdd.Id));

        Assert.False(controller.HasOwnCode);
    }

    [Fact]
    public void Restore_ALessonThatNoLongerExists_KeepsTheCode()
    {
        var controller = Create();

        controller.Restore(new SavedWork("class Mine {}", "removed-lesson"));

        Assert.Equal("class Mine {}", controller.Source);
        Assert.Null(controller.Lesson);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  \n ")]
    public void Restore_BlankCode_KeepsTheSample(string blank)
    {
        var controller = Create();
        var sample = controller.Source;

        controller.Restore(new SavedWork(blank, null));

        Assert.Equal(sample, controller.Source);
    }

    [Fact]
    public void Restore_AfterTheStudentTyped_KeepsWhatWasTyped()
    {
        var controller = Create();
        controller.Edit("class Typed {}");

        controller.Restore(new SavedWork("class Old {}", null));

        Assert.Equal("class Typed {}", controller.Source);
    }

    [Fact]
    public void Current_AfterLoadingAnExercise_NamesIt()
    {
        var controller = Create();

        controller.Load(EvenOrOdd);

        Assert.Equal(new SavedWork(EvenOrOdd.Source, EvenOrOdd.Id), controller.Work);
    }
}
