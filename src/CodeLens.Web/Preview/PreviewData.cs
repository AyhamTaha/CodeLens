using CodeLens.Core.Diagnostics;
using CodeLens.Web.Models;

namespace CodeLens.Web.Preview;

/// <summary>
/// Hand-written screens used to review the design. Nothing here is computed.
/// Delete this folder when the workspace is connected to the interpreter (Milestone 6).
/// </summary>
public static class PreviewData
{
    public static IReadOnlyList<PreviewScreen> Screens { get; } =
    [
        new("running", "Mid-run", new WorkspaceView
        {
            Source = """
                print("Adding scores");
                int[] scores = { 7, 4, 9 };
                int total = 0;
                for (int i = 0; i < scores.Length; i++) {
                    scores[i] += 1;
                    total += scores[i];
                }
                print("Total: " + total);
                """,
            Status = RunStatus.Paused,
            StepNumber = 10,
            CurrentLine = 6,
            Explanation = "Line 5 added 1 to scores[1], changing it from 4 to 5. Line 6 runs next.",
            Scopes =
            [
                new("Program",
                [
                    new("scores", "int[]", "{ 8, 5, 9 }", "{ 8, 4, 9 }"),
                    new("total", "int", "8")
                ]),
                new("for loop", [new("i", "int", "1")])
            ],
            Arrays = [new("scores", "int", [new("8"), new("5", "4"), new("9")])],
            Output = "Adding scores\n"
        }),

        new("input", "Waiting for input", new WorkspaceView
        {
            Source = """
                print("How old are you?");
                int age = readInt();
                print("Next year: " + (age + 1));
                """,
            Status = RunStatus.WaitingForInput,
            StepNumber = 1,
            CurrentLine = 2,
            Explanation = "The program is waiting for a whole number for age.",
            Output = "How old are you?\n",
            Input = new InputRequest("age", "int")
        }),

        new("error", "Error", new WorkspaceView
        {
            Source = """
                int total = 0;
                totl = total + 1;
                print(total);
                """,
            Status = RunStatus.HasErrors,
            Diagnostics =
            [
                new Diagnostic("CL3001", "'totl' is not declared.", new SourceSpan(2, 1, 4),
                    "Did you mean 'total'?")
            ]
        }),

        new("empty", "Empty", new WorkspaceView
        {
            Source = "// Type here to try the editor.\n",
            Status = RunStatus.NotStarted
        })
    ];
}
