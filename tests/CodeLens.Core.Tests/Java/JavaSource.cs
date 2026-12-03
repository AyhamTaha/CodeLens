namespace CodeLens.Core.Tests.Java;

/// <summary>
/// Puts statements inside a class and main. The wrapper shares the first and adds a last line, so
/// line numbers in a test are those of the statements.
/// </summary>
internal static class JavaSource
{
    private const string Open = "public class Main { public static void main(String[] args) { ";

    public static string Program(string body) => Open + body + "\n} }";

    /// <summary>As <see cref="Program"/>, with a Scanner called input. Creating it is the first step.</summary>
    public static string WithInput(string body) =>
        "import java.util.Scanner; " + Open + "Scanner input = new Scanner(System.in); " + body + "\n} }";
}
