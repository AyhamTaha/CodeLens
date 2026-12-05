using System.Collections.Immutable;
using System.Globalization;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;
using CodeLens.Core.Parsing;
using CodeLens.Core.Semantics;
using CodeLens.Core.Syntax;
using CodeLens.Core.Tests.Java;

namespace CodeLens.Core.Tests.Execution;

public sealed class ExpressionEvaluatorTests
{
    private const string Declarations =
        "int i = 7; int zero = 0; double d = 2.5; boolean b = true; String s = \"hi\"; int[] a = { 10, 20 }; int u; ";

    private static readonly Dictionary<string, Value?> Variables = new()
    {
        ["i"] = new IntValue(7),
        ["zero"] = new IntValue(0),
        ["d"] = new DoubleValue(2.5),
        ["b"] = new BoolValue(true),
        ["s"] = new StringValue("hi"),
        ["a"] = new ArrayReference(1, ScalarType.Int),
        ["u"] = null
    };

    private static readonly ArrayValue[] Heap =
        [new(ScalarType.Int, ImmutableList.Create<Value>(new IntValue(10), new IntValue(20)))];

    private static Expression ParseExpression(string expression)
    {
        var result = Wrapped.Parse($"r = {expression};");
        Assert.Empty(result.Diagnostics);
        var assignment = Assert.IsType<AssignmentStatement>(result.Program.Statements[0]);
        return Assert.IsAssignableFrom<Expression>(assignment.Value);
    }

    private static EvaluationResult Evaluate(string expression, ExecutionLimits? limits = null) =>
        new ExpressionEvaluator(limits ?? ExecutionLimits.Default)
            .Evaluate(ParseExpression(expression), name => Variables[name], heap: Heap);

    [Theory]
    [InlineData("1 + 2 * 3", "int", "7")]
    [InlineData("(1 + 2) * 3", "int", "9")]
    [InlineData("7 / 2", "int", "3")]
    [InlineData("-7 / 2", "int", "-3")]
    [InlineData("-7 % 3", "int", "-1")]
    [InlineData("7 / 2.0", "double", "3.5")]
    [InlineData("i + d", "double", "9.5")]
    [InlineData("d * 2", "double", "5.0")]
    [InlineData("5.5 % 2", "double", "1.5")]
    [InlineData("1.0 / 4", "double", "0.25")]
    [InlineData("-i", "int", "-7")]
    [InlineData("-d", "double", "-2.5")]
    [InlineData("-2147483648", "int", "-2147483648")]
    [InlineData("(-2147483648) % -1", "int", "0")]
    [InlineData("!b", "boolean", "false")]
    [InlineData("i > 3 && d < 3", "boolean", "true")]
    [InlineData("i <= 6 || i >= 8", "boolean", "false")]
    [InlineData("i == 7.0", "boolean", "true")]
    [InlineData("i != 7", "boolean", "false")]
    [InlineData("2147483647 + 1", "int", "-2147483648")]
    [InlineData("-2147483648 - 1", "int", "2147483647")]
    [InlineData("100000 * 100000", "int", "1410065408")]
    [InlineData("-(-2147483648)", "int", "-2147483648")]
    [InlineData("-2147483648 / -1", "int", "-2147483648")]
    [InlineData("d / 0.0", "double", "Infinity")]
    [InlineData("d % 0", "double", "NaN")]
    [InlineData("b == false", "boolean", "false")]
    [InlineData("s + \" there\"", "String", "hi there")]
    [InlineData("\"n=\" + i", "String", "n=7")]
    [InlineData("i + s", "String", "7hi")]
    [InlineData("\"v: \" + d + \" \" + b", "String", "v: 2.5 true")]
    [InlineData("1 + 2 + \"x\" + 1 + 2", "String", "3x12")]
    [InlineData("a[0] + a[1]", "int", "30")]
    [InlineData("a[a.length - 1]", "int", "20")]
    public void Evaluate_ValidExpression_MatchesItsCheckedType(string expression, string type, string text)
    {
        // The type checker and the evaluator must agree on the type of every expression.
        Assert.Empty(Wrapped.Check($"{Declarations}{type} r = {expression};").Diagnostics);

        var result = Evaluate(expression);

        Assert.Null(result.Error);
        Assert.Equal(type, result.Value!.Type.ToString());
        Assert.Equal(text, result.Value.ToText());
    }

    [Theory]
    [InlineData("false && 1 / zero == 0", "false")]
    [InlineData("true || 1 / zero == 0", "true")]
    [InlineData("false && u > 0", "false")]
    public void Evaluate_ShortCircuit_SkipsTheRightSide(string expression, string text)
    {
        Assert.Equal(text, Evaluate(expression).Value!.ToText());
    }

    [Theory]
    [InlineData("i / zero", "CL4002")]
    [InlineData("i % zero", "CL4002")]
    [InlineData("a[2]", "CL4004")]
    [InlineData("a[-1]", "CL4004")]
    public void Evaluate_InvalidOperation_ReturnsADiagnostic(string expression, string code)
    {
        var result = Evaluate(expression);

        Assert.Null(result.Value);
        Assert.Equal(code, result.Error!.Code);
    }

    [Fact]
    public void Evaluate_IndexOutOfRange_NamesIndexAndLength()
    {
        var error = Evaluate("a[5]").Error!;

        Assert.Contains("5", error.Message);
        Assert.Contains("length 2", error.Message);
    }

    [Fact]
    public void Evaluate_DoubleTooLarge_IsInfinity()
    {
        var huge = "1" + new string('0', 200) + ".0";

        Assert.Equal("Infinity", Evaluate($"{huge} * {huge}").Value!.ToText());
    }

    [Fact]
    public void Evaluate_TextLongerThanLimit_ReturnsADiagnostic()
    {
        var result = Evaluate("s + s", new ExecutionLimits { MaxStringLength = 3 });

        Assert.Equal(DiagnosticCodes.TextTooLong, result.Error!.Code);
    }

    [Fact]
    public void Evaluate_CommaDecimalCulture_StillUsesADot()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

            Assert.Equal("x2.5", Evaluate("\"x\" + d").Value!.ToText());
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Evaluate_RandomExpressionsThatPassTheChecker_NeverThrow()
    {
        string[] atoms = ["i", "zero", "d", "b", "s", "u", "a[0]", "a[i]", "a.length", "2147483647", "0.5", "\"q\"", "true"];
        string[] operators = ["+", "-", "*", "/", "%", "==", "!=", "<", ">=", "&&", "||"];
        string[] types = ["int", "double", "boolean", "String"];
        var random = new Random(2024);
        var accepted = 0;

        string Build(int depth) => depth == 0 || random.Next(3) == 0
            ? atoms[random.Next(atoms.Length)]
            : random.Next(6) switch
            {
                0 => $"-({Build(depth - 1)})",
                1 => $"!({Build(depth - 1)})",
                _ => $"({Build(depth - 1)} {operators[random.Next(operators.Length)]} {Build(depth - 1)})"
            };

        for (var run = 0; run < 4000; run++)
        {
            var expression = Build(3);
            foreach (var type in types)
            {
                if (Wrapped.Check($"{Declarations}{type} r = {expression};").HasErrors)
                {
                    continue;
                }

                accepted++;
                var result = Evaluate(expression);

                if (result.Value is { } value)
                {
                    // int is the only type that may widen.
                    Assert.True(value.Type.ToString() == type || (type == "double" && value.Type.ToString() == "int"),
                        expression);
                }
                else
                {
                    Assert.StartsWith("CL4", result.Error!.Code);
                }
            }
        }

        Assert.True(accepted > 200, $"Only {accepted} random expressions were type correct.");
    }
}
