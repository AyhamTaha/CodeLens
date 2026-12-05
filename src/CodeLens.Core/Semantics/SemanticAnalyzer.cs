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
    private ScopeStack _scopes = new();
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

        // Every method is known before any body is checked, so they can be declared in any order.
        analyzer.DeclareMethods(program.Methods);
        analyzer._scopes.TryDeclare("args", new Symbol(null));
        foreach (var statement in program.Statements)
        {
            analyzer.CheckStatement(statement);
        }

        foreach (var method in program.Methods)
        {
            analyzer.CheckMethod(method);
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
                    TypeOfSingle(output.Value);
                }

                break;
            case ScannerStatement scanner:
                CheckScanner(scanner);
                break;
            case CallStatement call:
                CheckCall(call.Call);
                break;
            case ReturnStatement result:
                CheckReturn(result);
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
            case ForEachStatement loop:
                CheckForEach(loop);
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
        var type = TypeSymbol.Of(declaration.Type);

        Value? constant = null;

        // The initializer is checked first: the new name is not visible inside it.
        if (type.IsArray)
        {
            CheckArrayInitializer(declaration, type);
        }
        else if (declaration.Initializer is NewArraySource or ArrayListSource)
        {
            ReportNotAnArray(declaration.Name, type, declaration.Initializer);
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
        if (_method is not null)
        {
            Report(DiagnosticCodes.ScannerMisuse, "In CodeLens only main can read input.", scanner.NameSpan,
                "Read in main and pass the value to the method.");
        }
        else if (_hasScanner)
        {
            Report(DiagnosticCodes.ScannerMisuse, "A program needs only one Scanner.", scanner.NameSpan,
                "Remove this line and keep using the first Scanner.");
        }

        _hasScanner = true;
        Declare(scanner.Name, new Symbol(null, IsScanner: true), scanner.NameSpan);
    }

    private void Declare(string name, Symbol symbol, SourceSpan span)
    {
        if (_method is null)
        {
            _namesOfMain.Add(name);
        }

        if (!_scopes.TryDeclare(name, symbol))
        {
            Report(DiagnosticCodes.AlreadyDeclared, $"'{name}' is already declared.", span,
                "Choose another name, or assign without writing the type.");
        }
    }

    private void CheckArrayInitializer(DeclarationStatement declaration, TypeSymbol type)
    {
        switch (declaration.Initializer)
        {
            case null:
                Report(DiagnosticCodes.ArrayMisuse, "An array must be created where it is declared.",
                    declaration.NameSpan, $"For example: {type} {declaration.Name} = {Creation(type, "5")};");
                break;
            case NewArraySource created:
                CheckNewArray(type, created);
                break;
            case ArrayListSource list:
                CheckList(type, list);
                break;
            default:
                RequireArray(type, TypeOf(declaration.Initializer), declaration.Initializer);
                break;
        }
    }

    private void CheckList(TypeSymbol type, ArrayListSource list)
    {
        var element = type.Element;
        foreach (var item in list.Elements)
        {
            if (item is ArrayListSource row)
            {
                if (element.IsArray)
                {
                    CheckList(element, row);
                }
                else
                {
                    Report(DiagnosticCodes.ArrayMisuse,
                        $"{Capitalized(element.WithArticle())} cannot be written as a list between braces.",
                        row.Span, "Remove the inner braces.");
                }
            }
            else if (element.IsArray)
            {
                RequireArray(element, TypeOf(item), item);
            }
            else
            {
                RequireAssignable(element, TypeOf(item), item);
            }
        }
    }

    private void CheckNewArray(TypeSymbol type, NewArraySource created)
    {
        RequireWholeNumber(TypeOf(created.Length), created.Length.Span, "An array length");
        if (created.RowLength is { } rowLength)
        {
            RequireWholeNumber(TypeOf(rowLength), rowLength.Span, "An array length");
        }

        var made = new TypeSymbol(created.ElementType, created.Rank);
        if (made != type)
        {
            Report(DiagnosticCodes.TypeMismatch,
                $"{Capitalized(type.WithArticle())} cannot hold a new {made}.", created.Span,
                $"Write {Creation(type, "...")}.");
        }
    }

    /// <summary>How an array of this type is created, such as new int[5][5].</summary>
    private static string Creation(TypeSymbol type, string length) => type.Rank == 1
        ? $"new {new TypeSymbol(type.Scalar)}[{length}]"
        : $"new {new TypeSymbol(type.Scalar)}[{length}][{length}]";

    /// <summary>An array variable can only refer to an array of its own type.</summary>
    private void RequireArray(TypeSymbol target, TypeSymbol? source, ValueSource value)
    {
        if (source is not { } type || type == target)
        {
            return;
        }

        Report(DiagnosticCodes.TypeMismatch,
            type.IsArray
                ? $"{Capitalized(target.WithArticle())} cannot refer to {type.WithArticle()}."
                : $"{Capitalized(target.WithArticle())} cannot be filled from a single {type}.",
            value.Span,
            type.IsArray ? "Both must be arrays of the same type." : $"Use {Creation(target, "...")}.");
    }

    private void ReportNotAnArray(string name, TypeSymbol type, ValueSource value) =>
        Report(DiagnosticCodes.TypeMismatch, $"'{name}' is a single {type}, not an array.", value.Span,
            $"Write {type}[] to declare an array.");

    private void CheckAssignment(AssignmentStatement assignment)
    {
        var target = TypeOfTarget(assignment.Target);

        if (assignment.Value is NewArraySource created)
        {
            if (target is { IsArray: true } array)
            {
                CheckNewArray(array, created);
            }
            else if (target is { } single)
            {
                ReportNotAnArray(assignment.Target.Name, single, created);
            }

            return;
        }

        var value = TypeOf(assignment.Value);
        if (target is not { } targetType || value is not { } valueType)
        {
            return;
        }

        if (assignment.Operator == AssignmentOperator.Assign)
        {
            if (targetType.IsArray)
            {
                RequireArray(targetType, valueType, assignment.Value);
            }
            else
            {
                RequireAssignable(targetType, valueType, assignment.Value);
            }

            return;
        }

        if (targetType.IsArray)
        {
            ReportWholeArray(assignment.Target.Name, assignment.Target.Span);
            return;
        }

        if (valueType.IsArray)
        {
            ReportWholeArray(assignment.Value);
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
        var target = TypeOfTarget(increment.Target);
        if (target is { IsArray: true })
        {
            ReportWholeArray(increment.Target.Name, increment.Target.Span);
        }
        else if (target is { IsNumeric: false } type)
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

        return target switch
        {
            { Index: null } => Lookup(target.Name, target.Span),
            { Row: null } => TypeOfElement(target.Name, target.Index, target.Span),
            _ => TypeOfRowElement(target.Row, target.Index, target.Span)
        };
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

    private void CheckForEach(ForEachStatement loop)
    {
        var type = TypeSymbol.Of(loop.Type);

        // The array is checked first: the new name is not visible in it.
        var source = TypeOf(loop.Source);
        if (source is { IsArray: false } single)
        {
            Report(DiagnosticCodes.NotAnArray,
                $"A for-each loop goes through an array, but this is {single.WithArticle()}.", loop.Source.Span,
                single == TypeSymbol.String
                    ? "To visit the characters, count with an index and use charAt(i)."
                    : "Write an array after the colon.");
        }
        else if (source is { } array && !type.Accepts(array.Element))
        {
            var element = array.Element;
            Report(DiagnosticCodes.TypeMismatch,
                $"{Capitalized(element.WithArticle())} cannot be stored in {type.WithArticle()}.", loop.NameSpan,
                $"The elements of this array have type {element}. Declare the variable with that type.");
        }

        _scopes.Push();
        Declare(loop.Name, new Symbol(type, loop.IsFinal), loop.NameSpan);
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
        if (source is { IsArray: true } && !target.IsArray)
        {
            ReportWholeArray(value);
        }
        else if (source is { } type && !target.Accepts(type) && !IsCharConstant(target, type, value))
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
