using System.Text;

namespace CodeLens.Web.Library;

/// <summary>
/// Puts the statements of a built-in program inside the class and main method that Java needs, so
/// that every example shows a complete program and the surrounding lines are written once.
/// </summary>
internal static class JavaTemplate
{
    private const string BodyIndent = "        ";

    public static string Program(string body)
    {
        var text = new StringBuilder();
        if (body.Contains("new Scanner(", StringComparison.Ordinal))
        {
            text.Append("import java.util.Scanner;\n\n");
        }

        text.Append("public class Main {\n");
        text.Append("    public static void main(String[] args) {\n");
        foreach (var line in body.ReplaceLineEndings("\n").Split('\n'))
        {
            if (line.Length > 0)
            {
                text.Append(BodyIndent).Append(line);
            }

            text.Append('\n');
        }

        return text.Append("    }\n}").ToString();
    }
}
