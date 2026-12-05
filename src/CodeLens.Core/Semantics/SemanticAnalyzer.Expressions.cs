using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Semantics;

public sealed partial class SemanticAnalyzer
{
    /// <summary>
    /// The type of a value, or null when it has a mistake that is already reported.
    /// Callers stay silent about null, so one mistake produces one message.
    /// An array name has an array type; places that need a single value use <see cref="TypeOfSingle"/>.
    /// </summary>
    private TypeSymbol? TypeOf(ValueSource value)
    {
        var type = TypeWithin(value);

        // Java works out a constant text before running, and reuses one object for it.
        if (type == TypeSymbol.String && value is Expression expression && ConstantOf(expression) is StringValue text)
        {
            _info.StringConstants[expression] = text;
        }

        return type;
    }

    private TypeSymbol? TypeWithin(ValueSource value) => value switch
    {
        IntLiteralExpression => TypeSymbol.Int,
        DoubleLiteralExpression => TypeSymbol.Double,
        BoolLiteralExpression => TypeSymbol.Bool,
        StringLiteralExpression => TypeSymbol.String,
        CharLiteralExpression => TypeSymbol.Char,
        CastExpression cast => TypeOfCast(cast),
        ConditionalExpression choice => TypeOfConditional(choice),
        MathCallExpression call => TypeOfMathCall(call),
        StringCallExpression call => TypeOfStringCall(call),
        CallExpression call => TypeOfCall(call),
        InputSource input => TypeOfInput(input),
        NameExpression name => Lookup(name.Name, name.Span),
        IndexExpression index => TypeOfElement(index.ArrayName, index.Index, index.Span),
        LengthExpression length => TypeOfLength(length),
        RowElementExpression element => TypeOfRowElement(element.Row, element.Index, element.Span),
        RowLengthExpression length => TypeOfRowLength(length),
        UnaryExpression unary => TypeOfUnary(unary),
        BinaryExpression binary => TypeOfBinary(binary),
        _ => throw new InvalidOperationException($"Unexpected value {value.GetType().Name}.")
    };

    private TypeSymbol? Lookup(string name, SourceSpan span)
    {
        // The span of an indexed target is longer than the name; point at the name only.
        var nameSpan = new SourceSpan(span.Line, span.Column, name.Length, span.Offset);
        var symbol = _scopes.Find(name);

        if (symbol is null)
        {
            ReportUnknown(name, nameSpan);
            return null;
        }

        if (symbol.Type is null)
        {
            Report(DiagnosticCodes.ScannerMisuse,
                symbol.IsScanner ? $"'{name}' is a Scanner, not a value." : $"'{name}' cannot be used.", nameSpan,
                symbol.IsScanner ? $"Read from it, for example: int n = {name}.nextInt();" : "Use your own variable.");
        }

        return symbol.Type;
    }

    private void ReportUnknown(string name, SourceSpan span)
    {
        if (_reportedUnknownNames.Add(name))
        {
            Report(DiagnosticCodes.UndeclaredName, $"'{name}' is not declared.", span, AdviceForUnknownName(name));
        }
    }

    private void RequireScanner(string name, SourceSpan span)
    {
        var symbol = _scopes.Find(name);
        if (symbol is null)
        {
            ReportUnknown(name, span);
        }
        else if (!symbol.IsScanner)
        {
            Report(DiagnosticCodes.ScannerMisuse, $"'{name}' is not a Scanner.", span,
                "Create one first: Scanner input = new Scanner(System.in);");
        }
    }

    private TypeSymbol? TypeOfInput(InputSource input)
    {
        RequireScanner(input.Scanner, input.ScannerSpan);

        return input.Method switch
        {
            ScannerMethod.NextInt => TypeSymbol.Int,
            ScannerMethod.NextDouble => TypeSymbol.Double,
            ScannerMethod.NextBoolean => TypeSymbol.Bool,
            ScannerMethod.NextChar => TypeSymbol.Char,
            _ => TypeSymbol.String
        };
    }

    private string AdviceForUnknownName(string name)
    {
        if (name is "True" or "False")
        {
            return $"Write {name.ToLowerInvariant()} in small letters.";
        }

        if (_method is not null && _namesOfMain.Contains(name))
        {
            return $"'{name}' belongs to main, and a method cannot see it. Pass it as a parameter.";
        }

        if (_scopes.WasDeclaredInEndedBlock(name))
        {
            return $"'{name}' was declared inside a block that has ended. Declare it before that block.";
        }

        return NameSuggester.Closest(name, _scopes.VisibleNames) is { } close
            ? $"Did you mean '{close}'?"
            : "Declare it before using it.";
    }

    /// <summary>The type of a value that must not be a whole array.</summary>
    private TypeSymbol? TypeOfSingle(ValueSource value)
    {
        var type = TypeOf(value);
        if (type is not { IsArray: true })
        {
            return type;
        }

        ReportWholeArray(value);
        return null;
    }

    private void ReportWholeArray(ValueSource value)
    {
        if (value is NameExpression name)
        {
            ReportWholeArray(name.Name, name.Span);
        }
        else
        {
            Report(DiagnosticCodes.ArrayMisuse, "A whole array cannot be used as a single value.", value.Span,
                "Use one element, or the length.");
        }
    }

    private void ReportWholeArray(string name, SourceSpan span) =>
        Report(DiagnosticCodes.ArrayMisuse, $"The array '{name}' cannot be used as a single value.", span,
            $"Use {name}[0] or {name}.length.");

    private TypeSymbol? TypeOfElement(string name, Expression index, SourceSpan span)
    {
        RequireWholeNumber(TypeOf(index), index.Span, "An index");

        if (Lookup(name, span) is not { } type)
        {
            return null;
        }

        if (type.IsArray)
        {
            return type.Element;
        }

        Report(DiagnosticCodes.NotAnArray, $"'{name}' is {type.WithArticle()}, not an array, so it has no elements.",
            span, "Remove the brackets, or declare it as an array.");
        return null;
    }

    private TypeSymbol? TypeOfRowElement(IndexExpression row, Expression index, SourceSpan span)
    {
        RequireWholeNumber(TypeOf(index), index.Span, "An index");

        if (TypeOf(row) is not { } type)
        {
            return null;
        }

        if (type.IsArray)
        {
            return type.Element;
        }

        Report(DiagnosticCodes.NotAnArray,
            $"'{row.ArrayName}[...]' is {type.WithArticle()}, not an array, so it has no elements.", span,
            "Remove the second pair of brackets.");
        return null;
    }

    private TypeSymbol? TypeOfRowLength(RowLengthExpression length)
    {
        if (TypeOf(length.Row) is not { } type)
        {
            return null;
        }

        if (type.IsArray)
        {
            return TypeSymbol.Int;
        }

        Report(DiagnosticCodes.NotAnArray,
            $"Only arrays have .length, and '{length.Row.ArrayName}[...]' is {type.WithArticle()}.", length.Span,
            type == TypeSymbol.String
                ? "The length of a String is a method: write length()."
                : "Only an array has .length.");
        return null;
    }

    private TypeSymbol? TypeOfLength(LengthExpression length)
    {
        if (Lookup(length.ArrayName, length.Span) is not { } type)
        {
            return null;
        }

        if (type.IsArray)
        {
            return TypeSymbol.Int;
        }

        Report(DiagnosticCodes.NotAnArray,
            $"Only arrays have .length, and '{length.ArrayName}' is {type.WithArticle()}.", length.Span,
            type == TypeSymbol.String
                ? $"The length of a String is a method: {length.ArrayName}.length()"
                : "Only an array, such as int[], has .length.");
        return null;
    }

    /// <summary>Java's rules for the type of ?:, for the types of the subset.</summary>
    private TypeSymbol? TypeOfConditional(ConditionalExpression choice)
    {
        CheckCondition(choice.Condition);
        var first = TypeOf(choice.WhenTrue);
        var second = TypeOf(choice.WhenFalse);
        if (first is not { } a || second is not { } b)
        {
            return null;
        }

        TypeSymbol? result = null;
        if (a == b)
        {
            result = a;
        }
        else if (a.IsNumeric && b.IsNumeric)
        {
            result = (a == TypeSymbol.Char && IsCharConstant(a, b, choice.WhenFalse)) ||
                (b == TypeSymbol.Char && IsCharConstant(b, a, choice.WhenTrue))
                    ? TypeSymbol.Char
                    : Promoted(a, b);
        }

        if (result is { } type)
        {
            _info.ConditionalTypes[choice] = type;
        }
        else
        {
            Report(DiagnosticCodes.InvalidOperands,
                $"The two choices of ?: must be of one kind, but they are {a.WithArticle()} and {b.WithArticle()}.",
                choice.Span, "Give both choices the same type.");
        }

        return result;
    }

    private TypeSymbol? TypeOfCast(CastExpression cast)
    {
        var target = new TypeSymbol(cast.Target);
        if (TypeOfSingle(cast.Operand) is { IsNumeric: false } operand)
        {
            Report(DiagnosticCodes.TypeMismatch, $"{Capitalized(operand.WithArticle())} cannot be cast to {target}.",
                cast.Span, operand == TypeSymbol.String
                    ? "A cast does not read the number written in a text."
                    : "Only numbers and characters can be cast.");
        }

        return target;
    }

    private TypeSymbol? TypeOfUnary(UnaryExpression unary)
    {
        if (TypeOfSingle(unary.Operand) is not { } operand)
        {
            return null;
        }

        var valid = unary.Operator == UnaryOperator.Negate ? operand.IsNumeric : operand == TypeSymbol.Bool;
        if (valid)
        {
            // -c on a char is arithmetic, so it gives an int.
            return operand == TypeSymbol.Char ? TypeSymbol.Int : operand;
        }

        var symbol = unary.Operator == UnaryOperator.Negate ? "-" : "!";
        Report(DiagnosticCodes.InvalidOperands, $"'{symbol}' cannot be used with {operand.WithArticle()}.", unary.Span,
            unary.Operator == UnaryOperator.Negate
                ? "Only numbers can be negated."
                : "! needs true or false, for example !(x > 0).");
        return null;
    }

    private TypeSymbol? TypeOfBinary(BinaryExpression binary)
    {
        // Both sides are checked even if the first fails, so all mistakes are found.
        var left = TypeOf(binary.Left);
        var right = TypeOf(binary.Right);

        if (left is not { } l || right is not { } r)
        {
            return null;
        }

        if (!l.IsArray && !r.IsArray)
        {
            return ResultOfBinary(binary.Operator, l, r, binary.Span);
        }

        // Java compares two arrays with == and != by asking whether they are the same array.
        if (binary.Operator is BinaryOperator.Equal or BinaryOperator.NotEqual && l.IsArray && r.IsArray)
        {
            if (l == r)
            {
                return TypeSymbol.Bool;
            }

            Report(DiagnosticCodes.InvalidOperands,
                $"'{Symbol(binary.Operator)}' cannot combine {l.WithArticle()} and {r.WithArticle()}.", binary.Span,
                "Compare two arrays of the same type.");
            return null;
        }

        ReportWholeArray(l.IsArray ? binary.Left : binary.Right);
        return null;
    }

    /// <summary>Which types each operator takes, as in Java for the types of the subset.</summary>
    private TypeSymbol? ResultOfBinary(BinaryOperator op, TypeSymbol left, TypeSymbol right, SourceSpan span)
    {
        var bothNumeric = left.IsNumeric && right.IsNumeric;
        var arithmetic = Promoted(left, right);

        TypeSymbol? result = op switch
        {
            BinaryOperator.Or or BinaryOperator.And =>
                left == TypeSymbol.Bool && right == TypeSymbol.Bool ? TypeSymbol.Bool : null,
            // Between two Strings, as between two arrays, these ask whether both are one object.
            BinaryOperator.Equal or BinaryOperator.NotEqual =>
                (left == right && (left == TypeSymbol.Bool || left == TypeSymbol.String)) || bothNumeric
                    ? TypeSymbol.Bool
                    : null,
            BinaryOperator.Less or BinaryOperator.LessOrEqual or
                BinaryOperator.Greater or BinaryOperator.GreaterOrEqual =>
                bothNumeric ? TypeSymbol.Bool : null,
            BinaryOperator.Add when left == TypeSymbol.String || right == TypeSymbol.String => TypeSymbol.String,
            _ => bothNumeric ? arithmetic : null
        };

        if (result is null)
        {
            Report(DiagnosticCodes.InvalidOperands,
                $"'{Symbol(op)}' cannot combine {left.WithArticle()} and {right.WithArticle()}.",
                span,
                (left == TypeSymbol.Char && right == TypeSymbol.String) ||
                    (left == TypeSymbol.String && right == TypeSymbol.Char)
                    ? "A char is written with single quotes, for example 'a'."
                    : AdviceForOperands(op));
        }

        return result;
    }

    private static string AdviceForOperands(BinaryOperator op) => op switch
    {
        BinaryOperator.Or or BinaryOperator.And => "Both sides must be true or false, for example: x > 0 && y > 0",
        BinaryOperator.Equal or BinaryOperator.NotEqual => "Compare two values of the same type.",
        BinaryOperator.Less or BinaryOperator.LessOrEqual or
            BinaryOperator.Greater or BinaryOperator.GreaterOrEqual => "Only numbers can be put in order.",
        _ => "Arithmetic needs two numbers. Only + joins text."
    };

    private static string Symbol(BinaryOperator op) => op switch
    {
        BinaryOperator.Or => "||",
        BinaryOperator.And => "&&",
        BinaryOperator.Equal => "==",
        BinaryOperator.NotEqual => "!=",
        BinaryOperator.Less => "<",
        BinaryOperator.LessOrEqual => "<=",
        BinaryOperator.Greater => ">",
        BinaryOperator.GreaterOrEqual => ">=",
        BinaryOperator.Add => "+",
        BinaryOperator.Subtract => "-",
        BinaryOperator.Multiply => "*",
        BinaryOperator.Divide => "/",
        _ => "%"
    };
}
