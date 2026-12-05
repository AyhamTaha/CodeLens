using CodeLens.Core.Diagnostics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Semantics;

/// <summary>The program's own methods: their declarations, their calls and return.</summary>
public sealed partial class SemanticAnalyzer
{
    private readonly Dictionary<string, MethodDeclaration> _methods = new(StringComparer.Ordinal);
    private readonly HashSet<string> _namesOfMain = new(StringComparer.Ordinal);

    /// <summary>The method whose body is being checked, or null in main.</summary>
    private MethodDeclaration? _method;

    private void DeclareMethods(IReadOnlyList<MethodDeclaration> methods)
    {
        foreach (var method in methods)
        {
            if (method.Name == "main" || !_methods.TryAdd(method.Name, method))
            {
                Report(DiagnosticCodes.AlreadyDeclared, $"There is already a method called '{method.Name}'.",
                    method.NameSpan, "CodeLens needs a different name for every method.");
            }
        }
    }

    /// <summary>A method sees only its parameters and its own variables.</summary>
    private void CheckMethod(MethodDeclaration method)
    {
        _method = method;
        _scopes = new ScopeStack();
        _reportedUnknownNames.Clear();

        foreach (var parameter in method.Parameters)
        {
            Declare(parameter.Name, new Symbol(TypeOf(parameter.Type)), parameter.NameSpan);
        }

        // Its top-level statements share one scope with the parameters, so none can repeat a name.
        foreach (var statement in method.Body.Statements)
        {
            CheckStatement(statement);
        }
    }

    private static TypeSymbol TypeOf(TypeSyntax type) => new(type.Element, type.IsArray);

    private TypeSymbol? TypeOfCall(CallExpression call)
    {
        if (CheckCall(call) is not { } method)
        {
            return null;
        }

        if (method.ReturnType is { } type)
        {
            return TypeOf(type);
        }

        Report(DiagnosticCodes.MethodMisuse, $"'{call.Name}' is void, so it gives no value.", call.Span,
            "Call it on a line of its own, or give it a return type.");
        return null;
    }

    /// <returns>The method called, or null if there is none of that name.</returns>
    private MethodDeclaration? CheckCall(CallExpression call)
    {
        if (!_methods.TryGetValue(call.Name, out var method))
        {
            // The arguments are still checked, so that their mistakes are found too.
            foreach (var argument in call.Arguments)
            {
                TypeOf(argument);
            }

            Report(DiagnosticCodes.UndeclaredName, $"There is no method called '{call.Name}'.", call.NameSpan,
                AdviceForUnknownCall(call.Name));
            return null;
        }

        if (call.Arguments.Count != method.Parameters.Count)
        {
            var wanted = method.Parameters.Count switch
            {
                0 => "no values",
                1 => "1 value",
                var count => $"{count} values"
            };
            var shape = string.Join(", ", method.Parameters.Select(p => $"{TypeOf(p.Type)} {p.Name}"));
            Report(DiagnosticCodes.MethodMisuse, $"'{call.Name}' needs {wanted}.", call.Span,
                $"It is declared as {call.Name}({shape}).");
        }

        for (var i = 0; i < call.Arguments.Count; i++)
        {
            var argument = call.Arguments[i];
            if (i >= method.Parameters.Count)
            {
                TypeOf(argument);
            }
            else
            {
                CheckArgument(TypeOf(method.Parameters[i].Type), argument);
            }
        }

        return method;
    }

    /// <summary>
    /// An argument is widened as in an assignment, but unlike there, Java never narrows a constant:
    /// an int cannot be passed where a char is wanted.
    /// </summary>
    private void CheckArgument(TypeSymbol wanted, Expression argument)
    {
        var type = TypeOf(argument);
        if (type is not { } actual)
        {
            return;
        }

        if (wanted.IsArray)
        {
            RequireArray(wanted, actual, argument);
        }
        else if (actual.IsArray)
        {
            ReportWholeArray(argument);
        }
        else if (!wanted.Accepts(actual))
        {
            Report(DiagnosticCodes.TypeMismatch,
                $"{Capitalized(actual.WithArticle())} cannot be passed as {wanted.WithArticle()}.", argument.Span,
                AdviceForMismatch(wanted, actual));
        }
    }

    private void CheckReturn(ReturnStatement statement)
    {
        if (_method?.ReturnType is not { } declared)
        {
            if (statement.Value is not null)
            {
                TypeOf(statement.Value);
                var name = _method?.Name ?? "main";
                Report(DiagnosticCodes.TypeMismatch, $"'{name}' is void, so it cannot return a value.",
                    statement.Value.Span, _method is null
                        ? "Write return; on its own."
                        : "Write return; or give the method a return type instead of void.");
            }

            return;
        }

        var wanted = TypeOf(declared);
        if (statement.Value is null)
        {
            Report(DiagnosticCodes.TypeMismatch, $"'{_method.Name}' must return {wanted.WithArticle()}.",
                statement.Span, "Write the value after return.");
        }
        else if (TypeOf(statement.Value) is { } actual)
        {
            if (wanted.IsArray)
            {
                RequireArray(wanted, actual, statement.Value);
            }
            else
            {
                RequireAssignable(wanted, actual, statement.Value);
            }
        }
    }

    private string AdviceForUnknownCall(string name) => name switch
    {
        "println" or "print" or "printf" or "write" or "echo" or "puts" => "Write System.out.println(value); in full.",
        "nextInt" or "nextDouble" or "nextLine" or "readInt" or "input" or "scanf" =>
            "Read through a Scanner, for example: int n = input.nextInt();",
        _ when NameSuggester.Closest(name, _methods.Keys) is { } close => $"Did you mean '{close}'?",
        _ when name is "abs" or "max" or "min" or "pow" or "sqrt" or "round" => $"Write Math.{name}(...).",
        _ => "Declare it in the class, outside main, for example: static int twice(int n) { return 2 * n; }"
    };
}
