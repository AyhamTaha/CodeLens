using System.Globalization;
using CodeLens.Core.Execution;
using CodeLens.Core.Semantics;
using CodeLens.Core.Syntax;
using CodeLens.Web.Models;

namespace CodeLens.Web.Services;

/// <summary>
/// Turns what the engine reports about a step's expressions into lines a student can follow:
/// the expression as written, then with its variables replaced by their values, then one line for
/// each operation. Nothing is evaluated here.
/// </summary>
public static class CalculationDescriber
{
    private const int MaxCalculations = 6;

    /// <summary>A longer calculation keeps its start and its last two lines.</summary>
    private const int MaxLines = 12;

    private const string LeftOut = "...";

    public static IReadOnlyList<CalculationView> Describe(
        IReadOnlyList<Calculation> calculations, ExecutionState state)
    {
        var shown = calculations.Take(MaxCalculations).Select(calculation => View(calculation, state)).ToList();

        if (calculations.Count > MaxCalculations)
        {
            var hidden = calculations.Count - MaxCalculations;
            shown.Add(new CalculationView(
                string.Create(CultureInfo.InvariantCulture,
                    $"{hidden} more {(hidden == 1 ? "calculation is" : "calculations are")} not shown."),
                [], []));
        }

        return shown;
    }

    private static CalculationView View(Calculation calculation, ExecutionState state)
    {
        var known = new Dictionary<Expression, Value>(ReferenceEqualityComparer.Instance);
        foreach (var part in calculation.Parts)
        {
            known[part.Node] = part.Value;
        }

        var lines = Lines(calculation);
        var notes = calculation.Parts
            .Select(part => NoteOn(part, known))
            .OfType<string>()
            .ToList();

        if (calculation.Waiting is { } call)
        {
            notes.Add($"Java now runs {ExpressionWriter.Write(call, known)}. " +
                "This line is finished after it returns.");
        }
        else if (calculation.Result is null)
        {
            notes.Add("The calculation stopped here.");
        }
        else if (Stored(calculation, state) is { } stored && stored.GetType() != calculation.Result.GetType())
        {
            var after = ExpressionWriter.TextOf(stored);
            AddIfNew(lines, after);
            notes.Add(NoteOnStoring(calculation, stored));
        }

        return new CalculationView(TitleOf(calculation), lines, notes.Distinct().ToList());
    }

    /// <summary>
    /// The variables are filled in all at once: an expression cannot change them, so the order in
    /// which Java reads them makes no difference. Operations follow in Java's order.
    /// </summary>
    private static List<string> Lines(Calculation calculation)
    {
        var reads = calculation.Parts.Where(part => part.Node is NameExpression).ToArray();
        Evaluated[][] stages =
        [
            [],
            reads,
            .. calculation.Parts.Where(part => part.Node is not NameExpression).Select(part => new[] { part })
        ];

        // Only the lines that will be shown are written.
        var cut = stages.Length > MaxLines ? MaxLines - 3 : stages.Length;
        var resume = stages.Length > MaxLines ? stages.Length - 2 : stages.Length;
        var known = new Dictionary<Expression, Value>(ReferenceEqualityComparer.Instance);
        var lines = new List<string>();

        for (var i = 0; i < stages.Length; i++)
        {
            foreach (var part in stages[i])
            {
                known[part.Node] = part.Value;
            }

            if (i < cut || i >= resume)
            {
                AddIfNew(lines, ExpressionWriter.Write(calculation.Expression, known));
            }
            else if (i == cut)
            {
                lines.Add(LeftOut);
            }
        }

        return lines;
    }

    private static void AddIfNew(List<string> lines, string line)
    {
        if (lines.Count == 0 || lines[^1] != line)
        {
            lines.Add(line);
        }
    }

    private static string TitleOf(Calculation calculation) => calculation.Role switch
    {
        CalculationRole.Value => "Value",
        CalculationRole.Index => "Index",
        CalculationRole.Condition => "Condition",
        CalculationRole.Printed => "Text to print",
        CalculationRole.Selector => "Switch value",
        CalculationRole.Length => "Array length",
        CalculationRole.RowLength => "Length of each row",
        CalculationRole.Row => "Row",
        CalculationRole.Returned => "Value to return",
        CalculationRole.Source => "Array to go through",
        CalculationRole.Element => calculation.ListRow is { } row
            ? string.Create(CultureInfo.InvariantCulture, $"Row {row}, element {calculation.Position}")
            : string.Create(CultureInfo.InvariantCulture, $"Element {calculation.Position}"),
        _ => throw new InvalidOperationException($"{calculation.Role} has no title.")
    };

    /// <summary>The value as it ended up in memory or was given back, if this result went there.</summary>
    private static Value? Stored(Calculation calculation, ExecutionState state) => (calculation.Role, state) switch
    {
        (_, { Error: not null }) => null,
        (CalculationRole.Returned, { Returned.Value: { } returned }) => returned,
        (CalculationRole.Value, { Change.NewValue: { } stored }) => stored,
        (CalculationRole.Element, { Change.NewValue: ArrayReference array }) => calculation.ListRow is { } row
            ? state.ArrayOf((ArrayReference)state.ArrayOf(array).Elements[row]).Elements[calculation.Position]
            : state.ArrayOf(array).Elements[calculation.Position],
        _ => null
    };

    private static string NoteOnStoring(Calculation calculation, Value stored)
    {
        var before = ExpressionWriter.TextOf(calculation.Result!);
        var type = stored.Type == TypeSymbol.Int ? "an int" : $"a {stored.Type}";
        var done = calculation.Role == CalculationRole.Returned ? "returned as" : "stored in";
        return $"It is {done} {type}, so {before} becomes {ExpressionWriter.TextOf(stored)}.";
    }

    private static string? NoteOn(Evaluated part, IReadOnlyDictionary<Expression, Value> known)
    {
        if (part.Node is not BinaryExpression binary)
        {
            return null;
        }

        var left = ValueOf(binary.Left, known)!;

        if (binary.Operator is BinaryOperator.And or BinaryOperator.Or)
        {
            var decided = binary.Operator == BinaryOperator.Or;
            return left is BoolValue value && value.Truth == decided
                ? $"The left side of {ExpressionWriter.SymbolOf(binary.Operator)} is " +
                    $"{ExpressionWriter.TextOf(value)}, so Java does not work out the right side."
                : null;
        }

        var right = ValueOf(binary.Right, known)!;
        if (binary.Operator is BinaryOperator.Equal or BinaryOperator.NotEqual)
        {
            return NoteOnReferences(left, right, same: ((BoolValue)part.Value).Truth ==
                (binary.Operator == BinaryOperator.Equal));
        }

        var arithmetic = binary.Operator is BinaryOperator.Add or BinaryOperator.Subtract
            or BinaryOperator.Multiply or BinaryOperator.Divide or BinaryOperator.Remainder;

        if (!arithmetic || part.Value is StringValue)
        {
            return null;
        }

        if ((left as CharValue ?? right as CharValue) is { } character)
        {
            return string.Create(CultureInfo.InvariantCulture,
                $"In arithmetic a char counts as its number: {ExpressionWriter.TextOf(character)} is " +
                $"{(int)character.Character}.");
        }

        return part.Value is IntValue result && left is IntValue a && right is IntValue b
            ? NoteOnWholeNumbers(binary.Operator, a.Number, b.Number, result.Number)
            : null;
    }

    /// <summary>Said when == finds two objects that a student might expect to count as equal.</summary>
    private static string? NoteOnReferences(Value? left, Value? right, bool same) => (left, right, same) switch
    {
        (StringValue a, StringValue b, false) when a.Text == b.Text =>
            "== asks whether both are the same object. These two have the same text but are two objects. " +
            "To compare text, use equals.",
        (ArrayReference, ArrayReference, false) =>
            "== asks whether both are the same array. These are two arrays, whatever their elements.",
        _ => null
    };

    private static string? NoteOnWholeNumbers(BinaryOperator op, int left, int right, int result)
    {
        if (op == BinaryOperator.Divide && (long)left % right != 0)
        {
            return string.Create(CultureInfo.InvariantCulture,
                $"{left} / {right} gives {result}: both are whole numbers, so Java drops the part after the point.");
        }

        long exact = op switch
        {
            BinaryOperator.Add => (long)left + right,
            BinaryOperator.Subtract => (long)left - right,
            BinaryOperator.Multiply => (long)left * right,
            BinaryOperator.Divide => (long)left / right,
            _ => result
        };

        return exact == result
            ? null
            : string.Create(CultureInfo.InvariantCulture,
                $"The exact answer, {exact}, does not fit in an int, so it wraps around to {result}.");
    }

    /// <summary>The value of a part that has been evaluated, or of a literal.</summary>
    private static Value? ValueOf(Expression expression, IReadOnlyDictionary<Expression, Value> known) =>
        known.TryGetValue(expression, out var value) ? value : expression switch
        {
            IntLiteralExpression literal => new IntValue(literal.Value),
            DoubleLiteralExpression literal => new DoubleValue(literal.Value),
            BoolLiteralExpression literal => new BoolValue(literal.Value),
            StringLiteralExpression literal => new StringValue(literal.Value),
            CharLiteralExpression literal => new CharValue(literal.Value),
            _ => null
        };
}
