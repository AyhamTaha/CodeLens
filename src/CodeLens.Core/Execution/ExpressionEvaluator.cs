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
    public EvaluationResult Evaluate(Expression expression, Func<string, Value?> read)
    {
        try
        {
            return new EvaluationResult(Visit(expression, read), null);
        }
        catch (RuntimeFaultException fault)
        {
            return new EvaluationResult(null, fault.Diagnostic);
        }
    }

    private Value Visit(Expression expression, Func<string, Value?> read) => expression switch
    {
        IntLiteralExpression literal => new IntValue(literal.Value),
        DoubleLiteralExpression literal => new DoubleValue(literal.Value),
        BoolLiteralExpression literal => new BoolValue(literal.Value),
        StringLiteralExpression literal => new StringValue(literal.Value),
        NameExpression name => Read(name.Name, name.Span, read),
        LengthExpression length => new IntValue(ReadArray(length.ArrayName, length.Span, read).Elements.Count),
        IndexExpression index => Element(index, read),
        UnaryExpression unary => Unary(unary, Visit(unary.Operand, read)),
        BinaryExpression binary => Binary(binary, read),
        _ => throw new InvalidOperationException($"Unknown expression {expression.GetType().Name}.")
    };

    private static Value Read(string name, SourceSpan span, Func<string, Value?> read) =>
        read(name) ?? throw Fault(DiagnosticCodes.UnassignedVariable, $"'{name}' has no value yet.", span,
            "Assign a value before reading it.");

    private static ArrayValue ReadArray(string name, SourceSpan span, Func<string, Value?> read) =>
        (ArrayValue)Read(name, span, read);

    private Value Element(IndexExpression expression, Func<string, Value?> read)
    {
        var array = ReadArray(expression.ArrayName, expression.Span, read);
        var index = ((IntValue)Visit(expression.Index, read)).Number;
        var length = array.Elements.Count;

        if (index < 0 || index >= length)
        {
            throw Fault(DiagnosticCodes.IndexOutOfRange,
                $"Index {index} is outside the array '{expression.ArrayName}' of length {length}.",
                expression.Span, $"Valid indexes are 0 to {length - 1}.");
        }

        return array.Elements[index];
    }

    private static Value Unary(UnaryExpression expression, Value operand) => (expression.Operator, operand) switch
    {
        (UnaryOperator.Not, BoolValue value) => new BoolValue(!value.Truth),
        (UnaryOperator.Negate, IntValue value) => ToInt(-(long)value.Number, expression.Span),
        (UnaryOperator.Negate, DoubleValue value) => new DoubleValue(-value.Number),
        _ => throw new InvalidOperationException($"{expression.Operator} cannot apply to {operand.Type}.")
    };

    private Value Binary(BinaryExpression expression, Func<string, Value?> read)
    {
        var left = Visit(expression.Left, read);

        // Short circuit: the right side is only evaluated when it can change the answer.
        if (expression.Operator is BinaryOperator.And or BinaryOperator.Or)
        {
            var decided = expression.Operator == BinaryOperator.Or;
            return ((BoolValue)left).Truth == decided ? left : Visit(expression.Right, read);
        }

        var right = Visit(expression.Right, read);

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
                : DoubleArithmetic(expression.Operator, ToDouble(left), ToDouble(right), expression.Span)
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
                    $"This text would be longer than {limits.MaxStringLength:N0} characters."), span);
        }

        return new StringValue(first + second);
    }

    /// <summary>Computes in 64 bits, then checks that the result still fits in an int.</summary>
    private static IntValue IntArithmetic(BinaryOperator op, long left, long right, SourceSpan span)
    {
        if (right == 0 && op is BinaryOperator.Divide or BinaryOperator.Remainder)
        {
            throw DivisionByZero(span);
        }

        return ToInt(op switch
        {
            BinaryOperator.Add => left + right,
            BinaryOperator.Subtract => left - right,
            BinaryOperator.Multiply => left * right,
            BinaryOperator.Divide => left / right,
            BinaryOperator.Remainder => left % right,
            _ => throw new InvalidOperationException($"{op} is not arithmetic.")
        }, span);
    }

    private static DoubleValue DoubleArithmetic(BinaryOperator op, double left, double right, SourceSpan span)
    {
        if (right == 0 && op is BinaryOperator.Divide or BinaryOperator.Remainder)
        {
            throw DivisionByZero(span);
        }

        var result = op switch
        {
            BinaryOperator.Add => left + right,
            BinaryOperator.Subtract => left - right,
            BinaryOperator.Multiply => left * right,
            BinaryOperator.Divide => left / right,
            BinaryOperator.Remainder => left % right,
            _ => throw new InvalidOperationException($"{op} is not arithmetic.")
        };

        return double.IsFinite(result)
            ? new DoubleValue(result)
            : throw Fault(DiagnosticCodes.Overflow, "The result is too large for a double.", span);
    }

    private static IntValue ToInt(long result, SourceSpan span) =>
        result is >= int.MinValue and <= int.MaxValue
            ? new IntValue((int)result)
            : throw Fault(DiagnosticCodes.Overflow, $"The result {result} does not fit in an int.", span,
                $"An int goes from {int.MinValue} to {int.MaxValue}. Use a double for larger numbers.");

    private static RuntimeFaultException DivisionByZero(SourceSpan span) =>
        Fault(DiagnosticCodes.DivisionByZero, "Cannot divide by zero.", span,
            "Check that the divisor is not zero before dividing.");

    private static RuntimeFaultException Fault(string code, string message, SourceSpan span, string? suggestion = null) =>
        new(new Diagnostic(code, message, span, suggestion));

    /// <summary>Leaves a deeply nested evaluation. It never escapes <see cref="Evaluate"/>.</summary>
    private sealed class RuntimeFaultException(Diagnostic diagnostic) : Exception
    {
        public Diagnostic Diagnostic { get; } = diagnostic;
    }
}
