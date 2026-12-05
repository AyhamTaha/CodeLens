using System.Globalization;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Semantics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Execution;

/// <summary>
/// Computes the value of an expression by walking its tree, O(nodes) apart from copying text.
/// It changes nothing. The expression must already have passed the type checker.
/// </summary>
public sealed partial class ExpressionEvaluator(ExecutionLimits limits)
{
    /// <param name="read">Returns the value of a declared variable, or null if it is unassigned.</param>
    /// <param name="elementsRead">If given, receives every array element whose value was used.</param>
    /// <param name="conditionalTypes">The type each ?: gives; without it the chosen value is kept as it is.</param>
    /// <param name="parts">If given, receives every part evaluated, except literals, in order.</param>
    /// <param name="heap">The arrays that references point to; needed by expressions that use one.</param>
    /// <param name="known">
    /// Values already taken, for nodes of this statement that must not be evaluated again: calls
    /// that have returned, and elements read before a call that may since have changed them.
    /// </param>
    public EvaluationResult Evaluate(Expression expression, Func<string, Value?> read,
        ICollection<ElementRead>? elementsRead = null,
        IReadOnlyDictionary<ConditionalExpression, TypeSymbol>? conditionalTypes = null,
        ICollection<Evaluated>? parts = null,
        IReadOnlyList<ArrayValue>? heap = null,
        IReadOnlyDictionary<Expression, Value>? known = null,
        IReadOnlyDictionary<Expression, StringValue>? constants = null,
        Func<string, StringValue>? intern = null)
    {
        try
        {
            var memory = new Memory(read, elementsRead, conditionalTypes, parts, heap ?? [], known, constants,
                intern);
            return new EvaluationResult(Visit(expression, memory), null);
        }
        catch (RuntimeFaultException fault)
        {
            return new EvaluationResult(null, fault.Diagnostic);
        }
        catch (CallNeededException needed)
        {
            return new EvaluationResult(null, null, needed.Request);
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

    private Value Visit(Expression expression, Memory memory)
    {
        var value = memory.Known is { } known && known.TryGetValue(expression, out var taken) ? taken
            : memory.Constants is { } constants && constants.TryGetValue(expression, out var constant) ? constant
            : Compute(expression, memory);

        // Only set while a constant is worked out before the run: every text then is the shared one.
        if (value is StringValue text && memory.Intern is { } intern)
        {
            value = intern(text.Text);
        }

        if (expression is not (IntLiteralExpression or DoubleLiteralExpression or BoolLiteralExpression
            or StringLiteralExpression or CharLiteralExpression))
        {
            memory.Parts?.Add(new Evaluated(expression, value));
        }

        return value;
    }

    private Value Compute(Expression expression, Memory memory) => expression switch
    {
        IntLiteralExpression literal => new IntValue(literal.Value),
        DoubleLiteralExpression literal => new DoubleValue(literal.Value),
        BoolLiteralExpression literal => new BoolValue(literal.Value),
        StringLiteralExpression literal => new StringValue(literal.Value),
        CharLiteralExpression literal => new CharValue(literal.Value),
        CastExpression cast => Visit(cast.Operand, memory).ConvertTo(cast.Target),
        ConditionalExpression choice => Choose(choice, memory),
        MathCallExpression call => MathCall(call, memory),
        StringCallExpression call => StringCall(call, memory),
        // A call that has returned is in the known values, so reaching here means it has not run.
        CallExpression call => throw new CallNeededException(new CallRequest(call,
            [.. call.Arguments.Select(argument => Visit(argument, memory))])),
        NameExpression name => Read(name.Name, name.Span, memory),
        LengthExpression length =>
            new IntValue(ArrayAt(ReadReference(length.ArrayName, length.Span, memory), memory).Elements.Count),
        IndexExpression index => Element(index, memory),
        RowElementExpression element => InRow(element, memory),
        RowLengthExpression length =>
            new IntValue(ArrayAt((ArrayReference)Visit(length.Row, memory), memory).Elements.Count),
        UnaryExpression unary => Unary(unary, Visit(unary.Operand, memory)),
        BinaryExpression binary => Binary(binary, memory),
        _ => throw new InvalidOperationException($"Unknown expression {expression.GetType().Name}.")
    };

    // The flow analysis refuses programs that could read a variable without a value.
    private static Value Read(string name, SourceSpan span, Memory memory) =>
        memory.Read(name) ?? throw new InvalidOperationException($"'{name}' has no value on line {span.Line}.");

    private static ArrayReference ReadReference(string name, SourceSpan span, Memory memory) =>
        (ArrayReference)Read(name, span, memory);

    private static ArrayValue ArrayAt(ArrayReference reference, Memory memory) => memory.Heap[reference.Object - 1];

    private Value Element(IndexExpression expression, Memory memory)
    {
        var reference = ReadReference(expression.ArrayName, expression.Span, memory);
        var index = Visit(expression.Index, memory).AsWholeNumber();
        return ElementAt(reference, expression.ArrayName, index, expression.Span, memory);
    }

    /// <summary>
    /// a[i][j] in Java's order: i, the row a[i], j. The row is read here and not through Visit,
    /// because its number is needed for its name and i must not be worked out twice at every level.
    /// </summary>
    private Value InRow(RowElementExpression expression, Memory memory)
    {
        var row = expression.Row;
        var number = Visit(row.Index, memory).AsWholeNumber();

        if (memory.Known is not { } known || !known.TryGetValue(row, out var found))
        {
            found = ElementAt(ReadReference(row.ArrayName, row.Span, memory), row.ArrayName, number, row.Span,
                memory);
            memory.Parts?.Add(new Evaluated(row, found));
        }

        var index = Visit(expression.Index, memory).AsWholeNumber();
        var name = string.Create(CultureInfo.InvariantCulture, $"{row.ArrayName}[{number}]");
        return ElementAt((ArrayReference)found, name, index, expression.Span, memory);
    }

    private static Value ElementAt(ArrayReference reference, string name, int index, SourceSpan span, Memory memory)
    {
        var array = ArrayAt(reference, memory);
        var length = array.Elements.Count;

        if (index < 0 || index >= length)
        {
            throw new RuntimeFaultException(IndexOutOfRange(name, index, length, span));
        }

        memory.ElementsRead?.Add(new ElementRead(name, index, reference.Object));
        return array.Elements[index];
    }

    /// <summary>Only the chosen side is evaluated.</summary>
    private Value Choose(ConditionalExpression expression, Memory memory)
    {
        var chosen = ((BoolValue)Visit(expression.Condition, memory)).Truth
            ? expression.WhenTrue
            : expression.WhenFalse;
        var value = Visit(chosen, memory);

        // The type of the whole expression, so that `true ? 1 : 2.0` gives 1.0.
        return memory.ConditionalTypes is { } types && types.TryGetValue(expression, out var type)
            ? value.ConvertTo(type.Scalar)
            : value;
    }

    private static Value Unary(UnaryExpression expression, Value operand) => (expression.Operator, operand) switch
    {
        (UnaryOperator.Not, BoolValue value) => new BoolValue(!value.Truth),
        (UnaryOperator.Negate, IntValue or CharValue) => new IntValue(unchecked(-operand.AsWholeNumber())),
        (UnaryOperator.Negate, LongValue value) => new LongValue(unchecked(-value.Number)),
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
            BinaryOperator.Less or BinaryOperator.LessOrEqual or BinaryOperator.Greater or
                BinaryOperator.GreaterOrEqual => new BoolValue(InOrder(expression.Operator, left, right)),
            // A String element that was never filled is null, and joins as the word "null".
            BinaryOperator.Add when IsText(left) || IsText(right) => Concatenate(left, right, expression.Span),
            _ when left is DoubleValue || right is DoubleValue =>
                DoubleArithmetic(expression.Operator, ToDouble(left), ToDouble(right)),
            _ when left is LongValue || right is LongValue =>
                LongArithmetic(expression.Operator, ToLong(left), ToLong(right), expression.Span),
            _ => IntArithmetic(expression.Operator, left.AsWholeNumber(), right.AsWholeNumber(), expression.Span)
        };
    }

    private static bool IsText(Value value) => value is StringValue or NullValue;

    private static bool IsNumber(Value value) => value is IntValue or DoubleValue or CharValue or LongValue;

    private static long ToLong(Value value) => value is LongValue number ? number.Number : value.AsWholeNumber();

    /// <summary>Whole numbers are compared exactly; with a double on either side, as doubles.</summary>
    private static bool InOrder(BinaryOperator op, Value left, Value right)
    {
        if (left is DoubleValue || right is DoubleValue)
        {
            var (a, b) = (ToDouble(left), ToDouble(right));
            return op switch
            {
                BinaryOperator.Less => a < b,
                BinaryOperator.LessOrEqual => a <= b,
                BinaryOperator.Greater => a > b,
                _ => a >= b
            };
        }

        var order = ToLong(left).CompareTo(ToLong(right));
        return op switch
        {
            BinaryOperator.Less => order < 0,
            BinaryOperator.LessOrEqual => order <= 0,
            BinaryOperator.Greater => order > 0,
            _ => order >= 0
        };
    }

    private static double ToDouble(Value value) => value switch
    {
        IntValue number => number.Number,
        DoubleValue number => number.Number,
        CharValue character => character.Character,
        LongValue number => number.Number,
        _ => throw new InvalidOperationException($"{value.Type} is not a number.")
    };

    private static bool AreEqual(Value left, Value right) =>
        IsText(left) ? ReferenceEquals(left, right)
        : !IsNumber(left) || !IsNumber(right) ? left.Equals(right)
        : left is DoubleValue || right is DoubleValue ? ToDouble(left) == ToDouble(right)

        : ToLong(left) == ToLong(right);

    private StringValue Concatenate(Value left, Value right, SourceSpan span)
    {
        var first = left.ToText();
        var second = right.ToText();

        // Checked before the two are joined, so that nothing too long is ever built.
        return first.Length + second.Length > limits.MaxStringLength
            ? throw TooLong(span)
            : new StringValue(first + second);
    }

    private StringValue Bounded(string text, SourceSpan span) =>
        text.Length > limits.MaxStringLength ? throw TooLong(span) : new StringValue(text);

    private RuntimeFaultException TooLong(SourceSpan span) =>
        Fault(DiagnosticCodes.TextTooLong,
            string.Create(CultureInfo.InvariantCulture,
                $"This text would be longer than {limits.MaxStringLength:N0} characters."), span,
            "Check whether a loop keeps adding to the same text.");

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

    /// <summary>64-bit arithmetic, which wraps around as int arithmetic does.</summary>
    private static LongValue LongArithmetic(BinaryOperator op, long left, long right, SourceSpan span)
    {
        if (right == 0 && op is BinaryOperator.Divide or BinaryOperator.Remainder)
        {
            throw Fault(DiagnosticCodes.DivisionByZero, "ArithmeticException: a whole number cannot be divided by zero.",
                span, "Check that the divisor is not zero before dividing.");
        }

        return new LongValue(unchecked(op switch
        {
            BinaryOperator.Add => left + right,
            BinaryOperator.Subtract => left - right,
            BinaryOperator.Multiply => left * right,
            BinaryOperator.Divide => right == -1 ? -left : left / right,
            BinaryOperator.Remainder => right == -1 ? 0 : left % right,
            _ => throw new InvalidOperationException($"{op} is not arithmetic.")
        }));
    }

    private static RuntimeFaultException Fault(string code, string message, SourceSpan span, string? suggestion = null) =>
        new(new Diagnostic(code, message, span, suggestion));

    /// <summary>What an evaluation may look at, and where it notes the elements it used.</summary>
    private readonly record struct Memory(
        Func<string, Value?> Read, ICollection<ElementRead>? ElementsRead,
        IReadOnlyDictionary<ConditionalExpression, TypeSymbol>? ConditionalTypes, ICollection<Evaluated>? Parts,
        IReadOnlyList<ArrayValue> Heap, IReadOnlyDictionary<Expression, Value>? Known,
        IReadOnlyDictionary<Expression, StringValue>? Constants, Func<string, StringValue>? Intern);

    /// <summary>Leaves an evaluation that cannot go on until a method has run.</summary>
    private sealed class CallNeededException(CallRequest request) : Exception
    {
        public CallRequest Request { get; } = request;
    }

    /// <summary>Leaves a deeply nested evaluation. It never escapes <see cref="Evaluate"/>.</summary>
    private sealed class RuntimeFaultException(Diagnostic diagnostic) : Exception
    {
        public Diagnostic Diagnostic { get; } = diagnostic;
    }
}
