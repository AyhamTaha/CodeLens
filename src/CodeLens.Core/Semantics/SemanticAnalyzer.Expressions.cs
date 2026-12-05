using CodeLens.Core.Diagnostics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Semantics;

public sealed partial class SemanticAnalyzer
{
    /// <summary>
    /// The type of a value, or null when it has a mistake that is already reported.
    /// Callers stay silent about null, so one mistake produces one message.
    /// Array names never have a type here: arrays are only used through [i] and .Length.
    /// </summary>
    private TypeSymbol? TypeOf(ValueSource value) => value switch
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
        InputSource input => TypeOfInput(input),
        NameExpression name => TypeOfName(name),
        IndexExpression index => TypeOfElement(index.ArrayName, index.Index, index.Span),
        LengthExpression length => TypeOfLength(length),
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

        if (_scopes.WasDeclaredInEndedBlock(name))
        {
            return $"'{name}' was declared inside a block that has ended. Declare it before that block.";
        }

        return NameSuggester.Closest(name, _scopes.VisibleNames) is { } close
            ? $"Did you mean '{close}'?"
            : "Declare it before using it.";
    }

    private TypeSymbol? TypeOfName(NameExpression name)
    {
        var type = Lookup(name.Name, name.Span);
        if (type is not { IsArray: true })
        {
            return type;
        }

        Report(DiagnosticCodes.ArrayMisuse, $"The array '{name.Name}' cannot be used as a single value.",
            name.Span, $"Use {name.Name}[0] or {name.Name}.length.");
        return null;
    }

    private TypeSymbol? TypeOfElement(string name, Expression index, SourceSpan span)
    {
        RequireWholeNumber(TypeOf(index), index.Span, "An index");

        if (Lookup(name, span) is not { } type)
        {
            return null;
        }

        if (type.IsArray)
        {
            return new TypeSymbol(type.Scalar);
        }

        Report(DiagnosticCodes.NotAnArray, $"'{name}' is {type.WithArticle()}, not an array, so it has no elements.",
            span, "Remove the brackets, or declare it as an array.");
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
        if (TypeOf(cast.Operand) is { IsNumeric: false } operand)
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
        if (TypeOf(unary.Operand) is not { } operand)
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

        return left is { } l && right is { } r ? ResultOfBinary(binary.Operator, l, r, binary.Span) : null;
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
            BinaryOperator.Equal or BinaryOperator.NotEqual =>
                (left == TypeSymbol.Bool && right == TypeSymbol.Bool) || bothNumeric ? TypeSymbol.Bool : null,
            BinaryOperator.Less or BinaryOperator.LessOrEqual or
                BinaryOperator.Greater or BinaryOperator.GreaterOrEqual =>
                bothNumeric ? TypeSymbol.Bool : null,
            BinaryOperator.Add when left == TypeSymbol.String || right == TypeSymbol.String => TypeSymbol.String,
            _ => bothNumeric ? arithmetic : null
        };

        if (result is null)
        {
            var comparesText = op is BinaryOperator.Equal or BinaryOperator.NotEqual &&
                left == TypeSymbol.String && right == TypeSymbol.String;
            Report(DiagnosticCodes.InvalidOperands,
                comparesText
                    ? $"'{Symbol(op)}' between two Strings is not supported yet."
                    : $"'{Symbol(op)}' cannot combine {left.WithArticle()} and {right.WithArticle()}.",
                span,
                comparesText
                    ? "In Java it asks whether both are the same object, not the same text. Use a.equals(b)."
                    : (left == TypeSymbol.Char && right == TypeSymbol.String) ||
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
