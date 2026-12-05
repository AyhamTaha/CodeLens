using System.Collections.Immutable;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Semantics;

/// <summary>
/// Two rules Java checks before a program runs: a variable must have a value on every path that
/// leads to a read of it ("definite assignment"), and every statement must be reachable.
/// It walks the tree once, carrying the set of variables that surely have a value. No program is run.
/// </summary>
/// <remarks>
/// A null set means "this point is never reached", where every variable counts as assigned. That is
/// the identity of intersection, so paths that cannot happen drop out by themselves. As in Java, the
/// value of a condition is only used when it is a constant, such as while (true).
/// </remarks>
internal sealed class FlowAnalyzer
{
    private readonly DiagnosticBag _diagnostics = new();
    private readonly Dictionary<string, Value> _constants = new(StringComparer.Ordinal);
    private readonly Stack<Loop> _loops = new();

    private readonly SemanticInfo _info;

    private FlowAnalyzer(SemanticInfo info) => _info = info;

    public static IReadOnlyList<Diagnostic> Analyze(ProgramSyntax program, SemanticInfo info)
    {
        var analyzer = new FlowAnalyzer(info);
        analyzer.Statements(program.Statements, new Point(Empty, true));
        foreach (var method in program.Methods)
        {
            analyzer.Method(method);
        }

        return analyzer._diagnostics.ToSortedList();
    }

    /// <summary>A method that gives a value must not be able to reach its closing brace.</summary>
    private void Method(MethodDeclaration method)
    {
        _constants.Clear();
        var assigned = method.Parameters.Aggregate(Empty, (set, parameter) => set.Add(parameter.Name));
        var end = Statements(method.Body.Statements, new Point(assigned, true));

        if (method.ReturnType is not null && end.Reachable)
        {
            _diagnostics.Report(DiagnosticCodes.MissingReturn,
                $"'{method.Name}' can reach its end without returning a value.", method.NameSpan,
                "Make sure every path ends with return, for example after the last if.");
        }
    }

    private static ImmutableHashSet<string> Empty { get; } = ImmutableHashSet.Create<string>(StringComparer.Ordinal);

    private Point Statements(IReadOnlyList<Statement> statements, Point point)
    {
        var declared = new List<string>();
        point = Sequence(statements, point, declared);
        return Forget(point, declared);
    }

    /// <param name="declared">Receives the names declared, which the caller drops when their block ends.</param>
    private Point Sequence(IReadOnlyList<Statement> statements, Point point, List<string> declared)
    {
        foreach (var statement in statements)
        {
            if (!point.Reachable)
            {
                Unreachable(statement.Span);
                break;
            }

            point = Visit(statement, point);
            if (statement is DeclarationStatement declaration)
            {
                declared.Add(declaration.Name);
            }
        }

        return point;
    }

    /// <summary>Drops the variables of a block that ends, so that a later one of the same name starts afresh.</summary>
    private Point Forget(Point point, IEnumerable<string> names)
    {
        foreach (var name in names)
        {
            _constants.Remove(name);
            point = point with { Assigned = point.Assigned?.Remove(name) };
        }

        return point;
    }

    private Point Visit(Statement statement, Point point) => statement switch
    {
        DeclarationStatement declaration => Declaration(declaration, point),
        ScannerStatement or DiscardInputStatement or CloseScannerStatement => point,
        CallStatement call => Read(call.Call, point),
        ReturnStatement result => Return(result, point),
        AssignmentStatement assignment => Assignment(assignment, point),
        IncrementStatement increment => Update(increment.Target, point),
        OutputStatement output => Read(output.Value, point),
        BlockStatement block => Statements(block.Statements, point),
        IfStatement branch => If(branch, point),
        WhileStatement loop => While(loop.Condition, loop.Body, null, point),
        DoWhileStatement loop => DoWhile(loop, point),
        ForEachStatement loop => ForEach(loop, point),
        ForStatement loop => For(loop, point),
        SwitchStatement choice => Switch(choice, point),
        BreakStatement => Leave(point, _loops.Peek().Breaks),
        // continue passes any switch on its way out and belongs to the loop around it.
        ContinueStatement => Leave(point, _loops.First(loop => !loop.IsSwitch).Continues),
        _ => throw new InvalidOperationException($"Unknown statement {statement.GetType().Name}.")
    };

    /// <summary>
    /// A section is entered from the switch value, or by running on from the section above. Without
    /// default, the switch can also be passed without entering any.
    /// </summary>
    private Point Switch(SwitchStatement statement, Point point)
    {
        point = Read(statement.Selector, point);
        var target = new Loop { IsSwitch = true };
        _loops.Push(target);

        var declared = new List<string>();
        var end = new Point(null, false);
        foreach (var section in statement.Sections)
        {
            end = Sequence(section.Statements, new Point(Meet(point.Assigned, end.Assigned), true), declared);
        }

        _loops.Pop();

        var hasDefault = statement.Sections.Any(section => section.Labels.Any(label => label.Value is null));
        var assigned = target.Breaks.Aggregate(end.Assigned, Meet);
        if (!hasDefault)
        {
            assigned = Meet(assigned, point.Assigned);
        }

        var passes = !hasDefault || end.Reachable || target.Breaks.Count > 0;
        return Forget(new Point(assigned, passes), declared);
    }

    private Point Declaration(DeclarationStatement declaration, Point point)
    {
        point = ReadSource(declaration.Initializer, point);

        if (declaration is { IsFinal: true, Initializer: Expression expression } &&
            ConstantExpression.ValueOf(expression, Constant, _info) is { } value)
        {
            _constants[declaration.Name] = value.ConvertTo(declaration.Type.Element);
        }

        return declaration.Initializer is null || point.Assigned is null
            ? point
            : point with { Assigned = point.Assigned.Add(declaration.Name) };
    }

    private Point Assignment(AssignmentStatement assignment, Point point)
    {
        var target = assignment.Target;

        // x += y reads x, and a[i] = y reads i.
        if (assignment.Operator != AssignmentOperator.Assign)
        {
            point = Update(target, point);
            return ReadSource(assignment.Value, point);
        }

        point = Read(target.Index, Read(target.Row, point));
        point = ReadSource(assignment.Value, point);
        return target.Index is null ? point with { Assigned = point.Assigned?.Add(target.Name) } : point;
    }

    private Point Update(AssignmentTarget target, Point point)
    {
        if (target.Index is not null)
        {
            return Read(target.Index, Read(target.Row, point));
        }

        Require(target.Name, target.Span, point);
        return point with { Assigned = point.Assigned?.Add(target.Name) };
    }

    private Point If(IfStatement branch, Point point)
    {
        point = Read(branch.Condition, point);
        var (whenTrue, whenFalse) = Split(branch.Condition, point.Assigned);

        var then = Statements(branch.Then.Statements, new Point(whenTrue, true));
        var otherwise = branch.Else is null
            ? new Point(whenFalse, true)
            : Visit(branch.Else, new Point(whenFalse, true));

        // As in Java, an if without else can always be passed, whatever its condition.
        return new Point(Meet(then.Assigned, otherwise.Assigned), then.Reachable || otherwise.Reachable);
    }

    /// <summary>while, and the core of for.</summary>
    private Point While(Expression? condition, BlockStatement body, Statement? update, Point point)
    {
        point = Read(condition, point);
        var constant = ConditionValue(condition);
        var (whenTrue, whenFalse) = Split(condition, point.Assigned);

        if (constant == false)
        {
            Unreachable(body.Span);
        }

        var loop = new Loop();
        _loops.Push(loop);
        var end = Statements(body.Statements, new Point(whenTrue, true));
        _loops.Pop();

        if (update is not null && (end.Reachable || loop.Continues.Count > 0))
        {
            Visit(update, new Point(loop.Continues.Aggregate(end.Assigned, Meet), true));
        }

        return new Point(loop.Breaks.Aggregate(whenFalse, Meet), constant != true || loop.Breaks.Count > 0);
    }

    private Point DoWhile(DoWhileStatement statement, Point point)
    {
        var loop = new Loop();
        _loops.Push(loop);
        var end = Statements(statement.Body.Statements, point);
        _loops.Pop();

        var reachesCondition = end.Reachable || loop.Continues.Count > 0;
        var atCondition = new Point(loop.Continues.Aggregate(end.Assigned, Meet), reachesCondition);
        atCondition = Read(statement.Condition, atCondition);

        var (_, whenFalse) = Split(statement.Condition, atCondition.Assigned);
        var passes = reachesCondition && ConditionValue(statement.Condition) != true;
        return new Point(loop.Breaks.Aggregate(whenFalse, Meet), passes || loop.Breaks.Count > 0);
    }

    /// <summary>The body may run no times, so only the array is sure to have been worked out afterwards.</summary>
    private Point ForEach(ForEachStatement statement, Point point)
    {
        point = Read(statement.Source, point);

        var loop = new Loop();
        _loops.Push(loop);
        Statements(statement.Body.Statements, new Point(point.Assigned?.Add(statement.Name), true));
        _loops.Pop();

        return Forget(new Point(loop.Breaks.Aggregate(point.Assigned, Meet), true), [statement.Name]);
    }

    private Point For(ForStatement statement, Point point)
    {
        if (statement.Initializer is not null)
        {
            point = Visit(statement.Initializer, point);
        }

        var after = While(statement.Condition, statement.Body, statement.Update, point);
        return statement.Initializer is DeclarationStatement declaration ? Forget(after, [declaration.Name]) : after;
    }

    /// <summary>Nothing runs after return.</summary>
    private Point Return(ReturnStatement statement, Point point)
    {
        Read(statement.Value, point);
        return new Point(null, false);
    }

    private static Point Leave(Point point, List<ImmutableHashSet<string>?> exits)
    {
        exits.Add(point.Assigned);
        return new Point(null, false);
    }

    private Value? Constant(string name) => _constants.GetValueOrDefault(name);

    /// <summary>True or false for a constant condition, null otherwise. A missing for condition is true.</summary>
    private bool? ConditionValue(Expression? condition) => condition is null
        ? true
        : (ConstantExpression.ValueOf(condition, Constant, _info) as BoolValue)?.Truth;

    /// <summary>What is assigned when the condition turns out true, and when it turns out false.</summary>
    private (ImmutableHashSet<string>? WhenTrue, ImmutableHashSet<string>? WhenFalse) Split(
        Expression? condition, ImmutableHashSet<string>? assigned) => ConditionValue(condition) switch
        {
            true => (assigned, null),
            false => (null, assigned),
            _ => (assigned, assigned)
        };

    private static ImmutableHashSet<string>? Meet(ImmutableHashSet<string>? a, ImmutableHashSet<string>? b) =>
        a is null ? b : b is null ? a : a.Intersect(b);

    private Point ReadSource(ValueSource? source, Point point)
    {
        switch (source)
        {
            case Expression expression:
                return Read(expression, point);
            case NewArraySource created:
                return Read(created.RowLength, Read(created.Length, point));
            case ArrayListSource list:
                return list.Elements.Aggregate(point, (current, element) => ReadSource(element, current));
            default:
                return point;
        }
    }

    /// <summary>Expressions assign nothing, so reading one never changes the set.</summary>
    private Point Read(Expression? expression, Point point)
    {
        switch (expression)
        {
            case NameExpression name:
                Require(name.Name, name.Span, point);
                break;
            case IndexExpression index:
                Read(index.Index, point);
                break;
            case RowElementExpression element:
                Read(element.Row, point);
                Read(element.Index, point);
                break;
            case RowLengthExpression length:
                Read(length.Row, point);
                break;
            case UnaryExpression unary:
                Read(unary.Operand, point);
                break;
            case CastExpression cast:
                Read(cast.Operand, point);
                break;
            case CallExpression call:
                foreach (var argument in call.Arguments)
                {
                    Read(argument, point);
                }

                break;
            case MathCallExpression call:
                foreach (var argument in call.Arguments)
                {
                    Read(argument, point);
                }

                break;
            case StringCallExpression call:
                Read(call.Target, point);
                foreach (var argument in call.Arguments)
                {
                    Read(argument, point);
                }

                break;
            case ConditionalExpression choice:
                Read(choice.Condition, point);
                var (whenTrue, whenFalse) = Split(choice.Condition, point.Assigned);
                Read(choice.WhenTrue, point with { Assigned = whenTrue });
                Read(choice.WhenFalse, point with { Assigned = whenFalse });
                break;
            case BinaryExpression binary:
                Read(binary.Left, point);
                Read(binary.Right, point);
                break;
        }

        return point;
    }

    private void Require(string name, SourceSpan span, Point point)
    {
        if (point.Assigned is { } assigned && !assigned.Contains(name))
        {
            _diagnostics.Report(DiagnosticCodes.NotInitialized, $"'{name}' might not have been initialized.", span,
                "Give it a value on every path before this line, for example where it is declared.");
        }
    }

    private void Unreachable(SourceSpan span) =>
        _diagnostics.Report(DiagnosticCodes.Unreachable, "This statement can never be reached.", span,
            "Check the loop, break or continue above it.");

    /// <param name="Assigned">Variables that surely have a value here, or null if never reached.</param>
    /// <param name="Reachable">Java's separate rule for whether the next statement can be reached.</param>
    private sealed record Point(ImmutableHashSet<string>? Assigned, bool Reachable);

    /// <summary>What break and continue leave: a loop, or for break also a switch.</summary>
    private sealed class Loop
    {
        public bool IsSwitch { get; init; }

        public List<ImmutableHashSet<string>?> Breaks { get; } = [];

        public List<ImmutableHashSet<string>?> Continues { get; } = [];
    }
}
