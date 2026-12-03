using CodeLens.Core.Execution;

namespace CodeLens.Core.Tests.Execution;

/// <summary>Complete programs, checked state by state.</summary>
public sealed class ProgramTraceTests
{
    private static string Trace(string source)
    {
        var session = TestPrograms.Debug(source);
        var lines = new List<string> { session.Current.Describe() };
        while (session.CanStepForward)
        {
            session.StepForward();
            lines.Add(session.Current.Describe());
        }

        return string.Join('\n', lines);
    }

    [Fact]
    public void Trace_DeclareAndChangeVariables()
    {
        var trace = Trace("""
            int total = 10;
            double rate;
            rate = 3;
            total -= 4;
            total++;
            System.out.println("total: " + total * rate);
            """);

        Assert.Equal("""
            Ready next=1 [] out=""
            Paused next=2 [int total=10] out=""
            Paused next=3 [int total=10, double rate=?] out=""
            Paused next=4 [int total=10, double rate=3.0] out=""
            Paused next=5 [int total=6, double rate=3.0] out=""
            Paused next=6 [int total=7, double rate=3.0] out=""
            Completed next=- [int total=7, double rate=3.0] out="total: 21.0\n"
            """.ReplaceLineEndings("\n"), trace);
    }

    [Fact]
    public void Trace_TypesAndOutput()
    {
        var state = TestPrograms.Debug("""
            String name = "Sam";
            boolean adult = 20 >= 18;
            double half = 5;
            half /= 2;
            int whole = 5 / 2;
            System.out.print(name + " ");
            System.out.print(adult);
            System.out.println("");
            name += 1;
            System.out.println(name + " " + half + " " + whole);
            """).RunToEnd();

        Assert.Equal(ExecutionStatus.Completed, state.Status);
        Assert.Equal("Sam true\nSam1 2.5 2\n", state.OutputText);
        Assert.Equal(10, state.StepCount);
    }
}
