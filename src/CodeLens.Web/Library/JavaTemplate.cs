using System.Text;

namespace CodeLens.Web.Library;

/// <summary>
/// Puts the statements of a built-in program inside the class and main method that Java needs, so
/// that every example shows a complete program and the surrounding lines are written once. Other
/// methods of the class are placed before main.
/// </summary>
internal static class JavaTemplate
{
    private const string BodyIndent = "        ";

    private const string MemberIndent = "    ";

    public static string Program(string body, string? methods = null)
    {
        var text = new StringBuilder();
        if (body.Contains("new Scanner(", StringComparison.Ordinal))
        {
            text.Append("import java.util.Scanner;\n\n");
        }

        text.Append("public class Main {\n");
        if (methods is not null)
        {
            Indent(text, methods, MemberIndent);
            text.Append('\n');
        }

        text.Append("    public static void main(String[] args) {\n");
        Indent(text, body, BodyIndent);
        return text.Append("    }\n}").ToString();
    }

    private static void Indent(StringBuilder text, string code, string indent)
    {
        foreach (var line in code.ReplaceLineEndings("\n").Split('\n'))
        {
            if (line.Length > 0)
            {
                text.Append(indent).Append(line);
            }

            text.Append('\n');
        }
    }
}
