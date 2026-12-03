using System.Globalization;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Execution;

/// <summary>
/// Computes the value of an expression by walking its tree, O(nodes) apart from copying text.
/// It changes nothing. The expression must already have passed the type checker.
/// </summary>
public sealed class ExpressionEvaluator(ExecutionLimits limits)
{
    /// <param name="read">Returns the value of a declared variable, or null if it is unassigned.</param>
    /// <param name="elementsRead">If given, receives every array element whose value was used.</param>
    public EvaluationResult Evaluate(Expression expression, Func<string, Value?> read,
        ICollection<ElementRead>? elementsRead = null)
    {
        try
        {
            return new EvaluationResult(Visit(expression, new Memory(read, elementsRead)), null);
        }
        catch (RuntimeFaultException fault)
        {
            return new EvaluationResult(null, fault.Diagnostic);
        }
    }

    internal static Diagnostic IndexOutOfRange(string array, int index, int length, SourceSpan span) =>
        new(DiagnosticCodes.IndexOutOfRange,
            string.Create(CultureInfo.InvariantCulture,
                $"ArrayIndexOutOfBoundsException: Index {index} is outside the array '{array}' of length {length}."),
            span, length switch
            {
                0 => "The array is empty, so it has no valid index.",
                1 => "The only valid index is 0.",
                _ => string.Create(CultureInfo.InvariantCulture, $"Valid indexes are 0 to {length - 1}.")
            });

    private Value Visit(Expression expression, Memory memory) => expression switch
    {
        IntLiteralExpression literal => new IntValue(literal.Value),
        DoubleLiteralExpression literal => new DoubleValue(literal.Value),
        BoolLiteralExpression literal => new BoolValue(literal.Value),
        StringLiteralExpression literal => new StringValue(literal.Value),
        NameExpression name => Read(name.Name, name.Span, memory),
        LengthExpression length => new IntValue(ReadArray(length.ArrayName, length.Span, memory).Elements.Count),
        IndexExpression index => Element(index, memory),
        UnaryExpression unary => Unary(unary, Visit(unary.Operand, memory)),
        BinaryExpression binary => Binary(binary, memory),
        _ => throw new InvalidOperationException($"Unknown expression {expression.GetType().Name}.")
    };

    // The flow analysis refuses programs that could read a variable without a value.
    private static Value Read(string name, SourceSpan span, Memory memory) =>
        memory.Read(name) ?? throw new InvalidOperationException($"'{name}' has no value on line {span.Line}.");

    private static ArrayValue ReadArray(string name, SourceSpan span, Memory memory) =>
        (ArrayValue)Read(name, span, memory);

    private Value Element(IndexExpression expression, Memory memory)
    {
        var array = ReadArray(expression.ArrayName, expression.Span, memory);
        var index = ((IntValue)Visit(expression.Index, memory)).Number;
        var length = array.Elements.Count;

        if (index < 0 || index >= length)
        {
            throw new RuntimeFaultException(
                IndexOutOfRange(expression.ArrayName, index, length, expression.Span));
        }

        memory.ElementsRead?.Add(new ElementRead(expression.ArrayName, index));
        return array.Elements[index];
    }

    private static Value Unary(UnaryExpression expression, Value operand) => (expression.Operator, operand) switch
    {
        (UnaryOperator.Not, BoolValue value) => new BoolValue(!value.Truth),
        (UnaryOperator.Negate, IntValue value) => new IntValue(unchecked(-value.Number)),
        (UnaryOperator.Negate, DoubleValue value) => new DoubleValue(-value.Number),
        _ => throw new InvalidOperationException($"{expression.Operator} cannot apply to {operand.Type}.")
    };

    private Value Binary(BinaryExpression expression, Memory memory)
    {
        var left = Visit(expression.Left, memory);

        // Short circuit: the right side is only evaluated when it can change the answer.
        if (expression.Operator is BinaryOperator.And or BinaryOperator.Or)
        {
            var decided = expression.Operator == BinaryOperator.Or;
            return ((BoolValue)left).Truth == decided ? left : Visit(expression.Right, memory);
        }

        var right = Visit(expression.Right, memory);

        return expression.Operator switch
        {
            BinaryOperator.Equal => new BoolValue(AreEqual(left, right)),
            BinaryOperator.NotEqual => new BoolValue(!AreEqual(left, right)),
            BinaryOperator.Less => new BoolValue(ToDouble(left) < ToDouble(right)),
            BinaryOperator.LessOrEqual => new BoolValue(ToDouble(left) <= ToDouble(right)),
            BinaryOperator.Greater => new BoolValue(ToDouble(left) > ToDouble(right)),
            BinaryOperator.GreaterOrEqual => new BoolValue(ToDouble(left) >= ToDouble(right)),
            BinaryOperator.Add when left is StringValue || right is StringValue =>
                Concatenate(left, right, expression.Span),
            _ => left is IntValue a && right is IntValue b
                ? IntArithmetic(expression.Operator, a.Number, b.Number, expression.Span)
                : DoubleArithmetic(expression.Operator, ToDouble(left), ToDouble(right))
        };
    }

    private static bool IsNumber(Value value) => value is IntValue or DoubleValue;

    private static double ToDouble(Value value) => value switch
    {
        IntValue number => number.Number,
        DoubleValue number => number.Number,
        _ => throw new InvalidOperationException($"{value.Type} is not a number.")
    };

    private static bool AreEqual(Value left, Value right) =>
        IsNumber(left) && IsNumber(right) ? ToDouble(left) == ToDouble(right) : left.Equals(right);

    private StringValue Concatenate(Value left, Value right, SourceSpan span)
    {
        var first = left.ToText();
        var second = right.ToText();

        if (first.Length + second.Length > limits.MaxStringLength)
        {
            throw Fault(DiagnosticCodes.TextTooLong,
                string.Create(CultureInfo.InvariantCulture,
                    $"This text would be longer than {limits.MaxStringLength:N0} characters."), span,
                "Check whether a loop keeps adding to the same text.");
        }

        return new StringValue(first + second);
    }

    /// <summary>
    /// Java's int arithmetic: 32 bits that wrap around without any error. Only dividing by zero fails.
    /// </summary>
    private static IntValue IntArithmetic(BinaryOperator op, int left, int right, SourceSpan span)
    {
        if (right == 0 && op is BinaryOperator.Divide or BinaryOperator.Remainder)
        {
            throw Fault(DiagnosticCodes.DivisionByZero, "ArithmeticException: an int cannot be divided by zero.",
                span, "Check that the divisor is not zero before dividing.");
        }

        return new IntValue(unchecked(op switch
        {
            BinaryOperator.Add => left + right,
            BinaryOperator.Subtract => left - right,
            BinaryOperator.Multiply => left * right,
            // The one quotient that does not fit, MIN_VALUE / -1, is MIN_VALUE again in Java.
            BinaryOperator.Divide => right == -1 ? -left : left / right,
            BinaryOperator.Remainder => right == -1 ? 0 : left % right,
            _ => throw new InvalidOperationException($"{op} is not arithmetic.")
        }));
    }

    /// <summary>IEEE arithmetic, as in Java: dividing by zero gives Infinity or NaN, not an error.</summary>
    private static DoubleValue DoubleArithmetic(BinaryOperator op, double left, double right) => new(op switch
    {
        BinaryOperator.Add => left + right,
        BinaryOperator.Subtract => left - right,
        BinaryOperator.Multiply => left * right,
        BinaryOperator.Divide => left / right,
        BinaryOperator.Remainder => left % right,
        _ => throw new InvalidOperationException($"{op} is not arithmetic.")
    });

    private static RuntimeFaultException Fault(string code, string message, SourceSpan span, string? suggestion = null) =>
        new(new Diagnostic(code, message, span, suggestion));

    /// <summary>What an evaluation may look at, and where it notes the elements it used.</summary>
    private readonly record struct Memory(Func<string, Value?> Read, ICollection<ElementRead>? ElementsRead);

    /// <summary>Leaves a deeply nested evaluation. It never escapes <see cref="Evaluate"/>.</summary>
    private sealed class RuntimeFaultException(Diagnostic diagnostic) : Exception
    {
        public Diagnostic Diagnostic { get; } = diagnostic;
    }
}
