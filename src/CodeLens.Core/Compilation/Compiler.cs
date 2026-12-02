using System.Collections.Immutable;
using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;
using CodeLens.Core.Semantics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Compilation;

/// <summary>
/// Checks a program and lowers its syntax tree to instructions, O(n).
/// Shorthand is rewritten here, so the interpreter has fewer cases: x += e and x++ become
/// plain assignments.
/// </summary>
public sealed class Compiler
{
    private readonly ImmutableArray<Instruction>.Builder _instructions = ImmutableArray.CreateBuilder<Instruction>();
    private readonly DiagnosticBag _diagnostics = new();

    private Compiler()
    {
    }

    public static CompileResult Compile(string source, ExecutionLimits? limits = null)
    {
        var checkedProgram = ProgramChecker.Check(source, limits);
        if (checkedProgram.HasErrors)
        {
            return new CompileResult(null, checkedProgram.Diagnostics);
        }

        var compiler = new Compiler();
        foreach (var statement in checkedProgram.Program.Statements)
        {
            compiler.Lower(statement);
        }

        var diagnostics = compiler._diagnostics.ToSortedList();
        var program = diagnostics.Count == 0 ? new CompiledProgram(compiler._instructions.ToImmutable()) : null;
        return new CompileResult(program, diagnostics);
    }

    private void Lower(Statement statement)
    {
        switch (statement)
        {
            case DeclarationStatement { Type.IsArray: true }:
                NotYet("Arrays", statement.Span);
                break;
            case DeclarationStatement { Initializer: InputSource }:
            case AssignmentStatement { Value: InputSource }:
                NotYet("Input", statement.Span);
                break;
            case DeclarationStatement declaration:
                _instructions.Add(new DeclareInstruction(declaration.Name, new TypeSymbol(declaration.Type.Element),
                    (Expression?)declaration.Initializer, declaration.Span));
                break;
            case AssignmentStatement { Target.Index: not null }:
            case IncrementStatement { Target.Index: not null }:
                NotYet("Arrays", statement.Span);
                break;
            case AssignmentStatement assignment:
                LowerAssignment(assignment);
                break;
            case IncrementStatement increment:
                var one = new IntLiteralExpression(1, increment.Span);
                var op = increment.IsDecrement ? BinaryOperator.Subtract : BinaryOperator.Add;
                AddUpdate(increment.Target, op, one, increment.Span);
                break;
            case OutputStatement output:
                _instructions.Add(new OutputInstruction(output.Value, output.AppendsNewLine, output.Span));
                break;
            case IfStatement:
                NotYet("'if'", statement.Span);
                break;
            case WhileStatement or ForStatement or BreakStatement or ContinueStatement:
                NotYet("Loops", statement.Span);
                break;
            default:
                throw new InvalidOperationException($"Unknown statement {statement.GetType().Name}.");
        }
    }

    private void LowerAssignment(AssignmentStatement assignment)
    {
        var value = (Expression)assignment.Value;
        BinaryOperator? op = assignment.Operator switch
        {
            AssignmentOperator.Add => BinaryOperator.Add,
            AssignmentOperator.Subtract => BinaryOperator.Subtract,
            AssignmentOperator.Multiply => BinaryOperator.Multiply,
            AssignmentOperator.Divide => BinaryOperator.Divide,
            AssignmentOperator.Remainder => BinaryOperator.Remainder,
            _ => null
        };

        if (op is { } compound)
        {
            AddUpdate(assignment.Target, compound, value, assignment.Span);
        }
        else
        {
            _instructions.Add(new AssignInstruction(assignment.Target.Name, value, assignment.Span));
        }
    }

    /// <summary>Emits target = target op operand.</summary>
    private void AddUpdate(AssignmentTarget target, BinaryOperator op, Expression operand, SourceSpan span)
    {
        var current = new NameExpression(target.Name, target.Span);
        _instructions.Add(new AssignInstruction(target.Name, new BinaryExpression(op, current, operand, span), span));
    }

    // Temporary: removed as Milestones 7 to 9 add these features to the interpreter.
    private void NotYet(string feature, SourceSpan span) =>
        _diagnostics.Report(DiagnosticCodes.NotExecutableYet,
            $"{feature} can be checked, but this version cannot run it yet.", span);
}
