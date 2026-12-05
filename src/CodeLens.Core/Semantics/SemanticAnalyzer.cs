using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Semantics;

/// <summary>
/// Walks the syntax tree once and checks names, scopes and types without running anything.
/// This file checks statements; expression types are in the other part.
/// </summary>
public sealed partial class SemanticAnalyzer
{
    private readonly DiagnosticBag _diagnostics = new();
    private readonly ScopeStack _scopes = new();
    private readonly HashSet<string> _reportedUnknownNames = new(StringComparer.Ordinal);
    private int _loopDepth;
    private bool _hasScanner;

    private readonly SemanticInfo _info;

    private SemanticAnalyzer(SemanticInfo info) => _info = info;

    /// <param name="info">Receives what later stages need to know about single nodes.</param>
    public static IReadOnlyList<Diagnostic> Analyze(ProgramSyntax program, SemanticInfo? info = null)
    {
        info ??= new SemanticInfo();
        var analyzer = new SemanticAnalyzer(info);
        analyzer._scopes.TryDeclare("args", new Symbol(null));
        foreach (var statement in program.Statements)
        {
            analyzer.CheckStatement(statement);
        }

        var diagnostics = analyzer._diagnostics.ToSortedList();

        // Whether a value is always assigned only makes sense for a program whose names and types are right.
        return diagnostics.Count > 0 ? diagnostics : FlowAnalyzer.Analyze(program, info);
    }

    private void CheckStatement(Statement statement)
    {
        switch (statement)
        {
            case DeclarationStatement declaration:
                CheckDeclaration(declaration);
                break;
            case AssignmentStatement assignment:
                CheckAssignment(assignment);
                break;
            case IncrementStatement increment:
                CheckIncrement(increment);
                break;
            case OutputStatement output:
                if (output.Value is not null)
                {
                    TypeOf(output.Value);
                }

                break;
            case ScannerStatement scanner:
                CheckScanner(scanner);
                break;
            case DiscardInputStatement discard:
                TypeOf(discard.Input);
                break;
            case CloseScannerStatement close:
                RequireScanner(close.Scanner, close.ScannerSpan);
                break;
            case DoWhileStatement loop:
                CheckLoopBody(loop.Body);
                CheckCondition(loop.Condition);
                break;
            case BlockStatement block:
                CheckBlock(block);
                break;
            case IfStatement branch:
                CheckCondition(branch.Condition);
                CheckBlock(branch.Then);
                if (branch.Else is not null)
                {
                    CheckStatement(branch.Else);
                }

                break;
            case WhileStatement loop:
                CheckCondition(loop.Condition);
                CheckLoopBody(loop.Body);
                break;
            case ForStatement loop:
                CheckFor(loop);
                break;
            case SwitchStatement choice:
                CheckSwitch(choice);
                break;
            case BreakStatement:
                if (_loopDepth == 0 && _switchDepth == 0)
                {
                    Report(DiagnosticCodes.LoopControlOutsideLoop, "'break' can only be used inside a loop or a switch.",
                        statement.Span, "Put it inside the braces of a for, while, do or switch.");
                }

                break;
            case ContinueStatement:
                if (_loopDepth == 0)
                {
                    Report(DiagnosticCodes.LoopControlOutsideLoop, "'continue' can only be used inside a loop.",
                        statement.Span, "Put it inside the braces of a for, while or do loop.");
                }

                break;
            default:
                throw new InvalidOperationException($"Unknown statement {statement.GetType().Name}.");
        }
    }

    private void CheckDeclaration(DeclarationStatement declaration)
    {
        var type = new TypeSymbol(declaration.Type.Element, declaration.Type.IsArray);

        Value? constant = null;

        // The initializer is checked first: the new name is not visible inside it.
        if (type.IsArray)
        {
            CheckArrayInitializer(declaration, type);
        }
        else if (declaration.Initializer is NewArraySource or ArrayListSource)
        {
            Report(DiagnosticCodes.TypeMismatch, $"'{declaration.Name}' is a single {type}, not an array.",
                declaration.Initializer.Span, $"Write {type}[] to declare an array.");
        }
        else if (declaration.Initializer is not null)
        {
            RequireAssignable(type, TypeOf(declaration.Initializer), declaration.Initializer);
            if (declaration is { IsFinal: true, Initializer: Expression expression })
            {
                constant = ConstantOf(expression)?.ConvertTo(type.Scalar);
            }
        }

        Declare(declaration.Name, new Symbol(type, declaration.IsFinal, Constant: constant), declaration.NameSpan);
    }

    private void CheckScanner(ScannerStatement scanner)
    {
        if (_hasScanner)
        {
            Report(DiagnosticCodes.ScannerMisuse, "A program needs only one Scanner.", scanner.NameSpan,
                "Remove this line and keep using the first Scanner.");
        }

        _hasScanner = true;
        Declare(scanner.Name, new Symbol(null, IsScanner: true), scanner.NameSpan);
    }

    private void Declare(string name, Symbol symbol, SourceSpan span)
    {
        if (!_scopes.TryDeclare(name, symbol))
        {
            Report(DiagnosticCodes.AlreadyDeclared, $"'{name}' is already declared.", span,
                "Choose another name, or assign without writing the type.");
        }
    }

    private void CheckArrayInitializer(DeclarationStatement declaration, TypeSymbol type)
    {
        var element = new TypeSymbol(type.Scalar);

        switch (declaration.Initializer)
        {
            case null:
                Report(DiagnosticCodes.ArrayMisuse, "An array must be created where it is declared.",
                    declaration.NameSpan, $"For example: {type} {declaration.Name} = new {element}[5];");
                break;
            case NewArraySource created:
                RequireWholeNumber(TypeOf(created.Length), created.Length.Span, "An array length");
                if (created.ElementType != type.Scalar)
                {
                    Report(DiagnosticCodes.TypeMismatch,
                        $"{Capitalized(type.WithArticle())} cannot hold a new {new TypeSymbol(created.ElementType, true)}.",
                        created.Span, $"Write new {element}[...].");
                }

                break;
            case ArrayListSource list:
                foreach (var item in list.Elements)
                {
                    RequireAssignable(element, TypeOf(item), item);
                }

                break;
            default:
                if (TypeOf(declaration.Initializer) is { } other)
                {
                    Report(DiagnosticCodes.TypeMismatch,
                        $"{Capitalized(type.WithArticle())} cannot be filled from a single {other}.",
                        declaration.Initializer.Span, "Use new or { ... }.");
                }

                break;
        }
    }

    private void CheckAssignment(AssignmentStatement assignment)
    {
        var target = TypeOfTarget(assignment.Target);
        var value = TypeOf(assignment.Value);

        if (target is not { } targetType || value is not { } valueType)
        {
            return;
        }

        if (assignment.Operator == AssignmentOperator.Assign)
        {
            RequireAssignable(targetType, valueType, assignment.Value);
            return;
        }

        // In Java x += y casts the result back to the type of x, so int += double is allowed.
        var op = ToBinaryOperator(assignment.Operator);
        if (ResultOfBinary(op, targetType, valueType, assignment.Span) is { } result &&
            !(targetType.IsNumeric && result.IsNumeric))
        {
            RequireAssignable(targetType, result, assignment.Value);
        }
    }

    private static BinaryOperator ToBinaryOperator(AssignmentOperator op) => op switch
    {
        AssignmentOperator.Add => BinaryOperator.Add,
        AssignmentOperator.Subtract => BinaryOperator.Subtract,
        AssignmentOperator.Multiply => BinaryOperator.Multiply,
        AssignmentOperator.Divide => BinaryOperator.Divide,
        AssignmentOperator.Remainder => BinaryOperator.Remainder,
        _ => throw new InvalidOperationException($"{op} is not a compound assignment.")
    };

    private void CheckIncrement(IncrementStatement increment)
    {
        if (TypeOfTarget(increment.Target) is { IsNumeric: false } type)
        {
            var symbol = increment.IsDecrement ? "--" : "++";
            Report(DiagnosticCodes.InvalidOperands, $"'{symbol}' needs a number, but this is {type.WithArticle()}.",
                increment.Span, "Only an int or double variable can be counted up or down.");
        }
    }

    /// <summary>The type that can be stored in the left side of an assignment.</summary>
    private TypeSymbol? TypeOfTarget(AssignmentTarget target)
    {
        if (target.Index is null && _scopes.Find(target.Name) is { IsFinal: true })
        {
            Report(DiagnosticCodes.FinalAssigned, $"'{target.Name}' is final, so it cannot be changed.",
                target.Span, "Remove final if the value has to change.");
            return null;
        }

        if (target.Index is not null)
        {
            return TypeOfElement(target.Name, target.Index, target.Span);
        }

        if (Lookup(target.Name, target.Span) is not { } type)
        {
            return null;
        }

        if (!type.IsArray)
        {
            return type;
        }

        Report(DiagnosticCodes.ArrayMisuse, $"The array '{target.Name}' cannot be changed as a whole.",
            target.Span, $"Change one element, for example {target.Name}[0].");
        return null;
    }

    private void CheckBlock(BlockStatement block)
    {
        _scopes.Push();
        foreach (var statement in block.Statements)
        {
            CheckStatement(statement);
        }

        _scopes.Pop();
    }

    private void CheckLoopBody(BlockStatement body)
    {
        _loopDepth++;
        CheckBlock(body);
        _loopDepth--;
    }

    private void CheckFor(ForStatement loop)
    {
        // Variables declared in the header belong to the loop.
        _scopes.Push();

        if (loop.Initializer is not null)
        {
            CheckStatement(loop.Initializer);
        }

        if (loop.Condition is not null)
        {
            CheckCondition(loop.Condition);
        }

        if (loop.Update is not null)
        {
            CheckStatement(loop.Update);
        }

        CheckLoopBody(loop.Body);
        _scopes.Pop();
    }

    private void CheckCondition(Expression condition)
    {
        if (TypeOf(condition) is { } type && type != TypeSymbol.Bool)
        {
            Report(DiagnosticCodes.ConditionNotBool,
                $"A condition must be true or false, but this is {type.WithArticle()}.", condition.Span,
                type == TypeSymbol.String
                    ? "To compare text, use equals, for example: s.equals(\"yes\")"
                    : "Compare it, for example: x > 0");
        }
    }


    private void RequireAssignable(TypeSymbol target, TypeSymbol? source, ValueSource value)
    {
        if (source is { } type && !target.Accepts(type) && !IsCharConstant(target, type, value))
        {
            Report(DiagnosticCodes.TypeMismatch,
                $"{Capitalized(type.WithArticle())} cannot be stored in {target.WithArticle()}.", value.Span,
                AdviceForMismatch(target, type));
        }
    }

    /// <summary>Java stores a whole number in a char when it is a constant that fits: char c = 65;</summary>
    private bool IsCharConstant(TypeSymbol target, TypeSymbol source, ValueSource value) =>
        target == TypeSymbol.Char && source == TypeSymbol.Int && value is Expression expression &&
        ConstantOf(expression) is IntValue { Number: >= char.MinValue and <= char.MaxValue };

    private Value? ConstantOf(Expression expression) =>
        ConstantExpression.ValueOf(expression, name => _scopes.Find(name)?.Constant, _info);

    /// <summary>For places that only take an int, where "use another variable type" would be wrong advice.</summary>
    private void RequireWholeNumber(TypeSymbol? type, SourceSpan span, string what)
    {
        if (type is { IsWholeNumber: false } actual)
        {
            Report(DiagnosticCodes.TypeMismatch, $"{what} must be an int, but this is {actual.WithArticle()}.", span,
                "Use a whole number, or a variable declared with int.");
        }
    }

    private static string AdviceForMismatch(TypeSymbol target, TypeSymbol source)
    {
        if (target == TypeSymbol.String)
        {
            return "To turn a value into text, join it to text: \"\" + value";
        }

        if (source == TypeSymbol.Long)
        {
            return "Math.round gives a long, a larger kind of whole number. Write (int) before it.";
        }

        if (target == TypeSymbol.Char)
        {
            return source == TypeSymbol.String
                ? "A char is written with single quotes, for example 'a'."
                : "Java will not turn a number into a char by itself. Write (char) before it.";
        }

        if (source == TypeSymbol.String)
        {
            return target == TypeSymbol.Bool
                ? "Remove the quotes: a boolean is written true or false."
                : "Remove the quotes to write a number, or read one with " +
                    $"{(target == TypeSymbol.Int ? "nextInt" : "nextDouble")}().";
        }

        if (target == TypeSymbol.Bool)
        {
            return "A boolean holds true, false or a comparison such as x > 0.";
        }

        return source == TypeSymbol.Bool
            ? "Use a boolean variable to hold true or false."
            : "Java will not drop the fraction by itself. Use a double variable, or cast with (int).";
    }

    private static string Capitalized(string text) => char.ToUpperInvariant(text[0]) + text[1..];

    private void Report(string code, string message, SourceSpan span, string? suggestion = null) =>
        _diagnostics.Report(code, message, span, suggestion);
}
