using CodeLens.Core.Checking;
using CodeLens.Core.Execution;
using CodeLens.Web.Library;

namespace CodeLens.Web.Tests.Library;

/// <summary>
/// What the challenges promise as a set. LibraryTests runs every starter and solution, as it does
/// for the exercises.
/// </summary>
public sealed class ChallengeTests
{
    [Fact]
    public void Challenges_AreFourOfEachLevel_EasiestFirst() =>
        Assert.Equal(
            [
                "even-sum", "largest-of-three", "count-digits", "count-vowels",
                "prime", "palindrome", "second-largest", "fizz-buzz",
                "common-divisor", "different-values", "pascal", "turn-table"
            ],
            Challenges.All.OrderBy(challenge => challenge.Level).Select(challenge => challenge.Id));

    [Fact]
    public void Challenges_HaveALevel_AndExercisesHaveNone()
    {
        Assert.All(Enum.GetValues<ChallengeLevel>(),
            level => Assert.Equal(4, Challenges.All.Count(challenge => challenge.Level == level)));
        Assert.All(Exercises.All, exercise => Assert.Null(exercise.Level));
    }

    [Fact]
    public void Challenges_AreCheckedWithAtLeastFourRuns() =>
        Assert.All(Challenges.All, challenge => Assert.True(challenge.Cases.Length >= 4, challenge.Id));

    /// <summary>The list names entries by their titles, so no two may share one.</summary>
    [Fact]
    public void Titles_AreUniqueInTheWholeLibrary()
    {
        var titles = CodeExamples.All.Cast<LibraryEntry>().Concat(Exercises.All).Concat(Challenges.All)
            .Select(entry => entry.Title)
            .ToList();

        Assert.Equal(titles.Count, titles.Distinct().Count());
    }

    /// <summary>The usual wrong turns must be caught, or the mark means nothing.</summary>
    [Theory]
    [InlineData("even-sum", "i <= n", "i < n")]
    [InlineData("largest-of-three", "if (c > largest)", "if (c < largest)")]
    [InlineData("count-digits", "do {", "while (n != 0) {")]
    [InlineData("count-vowels", ".toLowerCase()", "")]
    [InlineData("prime", "n > 1", "n > 0")]
    [InlineData("second-largest", "} else if (x > second) {", "} else if (x < second) {")]
    [InlineData("fizz-buzz", "i % 15 == 0", "i % 15 == 1")]
    [InlineData("different-values", "j < i", "j < 0")]
    [InlineData("turn-table", "table[row][column] + \" \"", "table[column][row] + \" \"")]
    public void Challenge_ACommonMistake_DoesNotPass(string id, string right, string wrong)
    {
        var challenge = Challenges.All.Single(entry => entry.Id == id);
        Assert.Contains(right, challenge.Solution);
        var mistaken = challenge.Solution.Replace(right, wrong);
        if (id == "count-digits")
        {
            // Without the do, zero has no digits.
            mistaken = mistaken.Replace("} while (n != 0);", "}");
        }

        var report = SolutionChecker.Check(mistaken, challenge.Cases, ExecutionLimits.Default);

        Assert.Empty(report.CompileErrors);
        Assert.False(report.Passed);
    }
}
