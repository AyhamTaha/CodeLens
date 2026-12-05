using CodeLens.Core.Diagnostics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Semantics;

/// <summary>Which arguments each method takes and what it gives, following Java's choice of overload.</summary>
public sealed partial class SemanticAnalyzer
{
    private TypeSymbol? TypeOfMathCall(MathCallExpression call)
    {
        var arguments = TypesOf(call.Arguments);
        var name = "Math." + call.Method.ToString().ToLowerInvariant();
        var wanted = call.Method is MathMethod.Max or MathMethod.Min or MathMethod.Pow ? 2 : 1;

        if (arguments is null)
        {
            return null;
        }

        if (arguments.Count != wanted || !arguments.All(type => type.IsNumeric))
        {
            Report(DiagnosticCodes.MethodMisuse,
                $"{name} needs {(wanted == 1 ? "one number" : "two numbers")}.", call.Span,
                wanted == 1 ? $"For example: {name}(x)" : $"For example: {name}(a, b)");
            return null;
        }

        return call.Method switch
        {
            MathMethod.Pow or MathMethod.Sqrt => TypeSymbol.Double,
            // round of a double gives a long; of an int it chooses the float version, which gives an int.
            MathMethod.Round => arguments[0] == TypeSymbol.Double ? TypeSymbol.Long : TypeSymbol.Int,
            MathMethod.Abs => Promoted(arguments[0], arguments[0]),
            _ => Promoted(arguments[0], arguments[1])
        };
    }

    /// <summary>The type of arithmetic on two numbers; a char counts as an int.</summary>
    private static TypeSymbol Promoted(TypeSymbol left, TypeSymbol right) =>
        left == TypeSymbol.Double || right == TypeSymbol.Double ? TypeSymbol.Double
        : left == TypeSymbol.Long || right == TypeSymbol.Long ? TypeSymbol.Long
        : TypeSymbol.Int;

    private TypeSymbol? TypeOfStringCall(StringCallExpression call)
    {
        var name = NameOf(call.Method);
        var target = TypeOfReceiver(call, name);
        var arguments = TypesOf(call.Arguments);

        if (target is not { } type || arguments is null)
        {
            return null;
        }

        if (type != TypeSymbol.String)
        {
            Report(DiagnosticCodes.MethodMisuse, $"{Capitalized(type.WithArticle())} has no method {name}().",
                call.MethodSpan, call.Method == StringMethod.Equals
                    ? "Compare numbers, chars and booleans with ==."
                    : "Only a String has methods.");
            return null;
        }

        var (fits, result, example) = call.Method switch
        {
            StringMethod.Length => (arguments.Count == 0, TypeSymbol.Int, "s.length()"),
            StringMethod.CharAt => (arguments is [{ IsWholeNumber: true }], TypeSymbol.Char, "s.charAt(0)"),
            StringMethod.Equals or StringMethod.EqualsIgnoreCase =>
                (arguments.Count == 1 && arguments[0] == TypeSymbol.String, TypeSymbol.Bool, $"s.{name}(\"text\")"),
            StringMethod.Substring => (arguments.Count is 1 or 2 && arguments.All(a => a.IsWholeNumber),
                TypeSymbol.String, "s.substring(1, 3)"),
            StringMethod.IndexOf => (
                arguments.Count is 1 or 2 && (arguments[0].IsWholeNumber || arguments[0] == TypeSymbol.String) &&
                    (arguments.Count == 1 || arguments[1].IsWholeNumber),
                TypeSymbol.Int, "s.indexOf('a')"),
            _ => (arguments.Count == 0, TypeSymbol.String, $"s.{name}()")
        };

        if (!fits)
        {
            Report(DiagnosticCodes.MethodMisuse, $"{name}() cannot be called with these values.", call.Span,
                call.Method == StringMethod.Equals && arguments is [var only] && only == TypeSymbol.Char
                    ? "To compare one character, write s.charAt(0) == 'a'."
                    : $"For example: {example}");
        }

        return result;
    }

    /// <summary>The type of what a method is called on. An array is named here, to explain a.length().</summary>
    private TypeSymbol? TypeOfReceiver(StringCallExpression call, string method)
    {
        if (call.Target is not NameExpression variable || _scopes.Find(variable.Name)?.Type is not { IsArray: true })
        {
            return TypeOf(call.Target);
        }

        Report(DiagnosticCodes.MethodMisuse,
            call.Method == StringMethod.Length
                ? "The length of an array is not a method."
                : $"An array has no method {method}().",
            call.MethodSpan,
            call.Method == StringMethod.Length
                ? $"Write {variable.Name}.length without parentheses."
                : $"Use one element, for example {variable.Name}[0].{method}(...).");
        return null;
    }

    /// <returns>The types of all arguments, or null if one has a mistake that is already reported.</returns>
    private List<TypeSymbol>? TypesOf(IReadOnlyList<Expression> arguments)
    {
        var types = arguments.Select(argument => TypeOfSingle(argument)).ToList();
        return types.All(type => type is not null) ? types.Select(type => type!.Value).ToList() : null;
    }

    private static string NameOf(StringMethod method)
    {
        var name = method.ToString();
        return char.ToLowerInvariant(name[0]) + name[1..];
    }
}
