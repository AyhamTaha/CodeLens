using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;
using CodeLens.Core.Semantics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Compilation;

/// <summary>
/// Checks a program and lowers its syntax tree to a flat instruction list, O(n).
/// Blocks and loops become scope instructions and jumps. Shorthand is rewritten, so the
/// interpreter has fewer cases: x += e and x++ become plain assignments.
/// </summary>
public sealed partial class Compiler
{
    private readonly List<Instruction> _instructions = [];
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
        var program = diagnostics.Count == 0 ? new CompiledProgram([.. compiler._instructions]) : null;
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
                Emit(new DeclareInstruction(declaration.Name, new TypeSymbol(declaration.Type.Element),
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
                EmitUpdate(increment.Target, op, one, increment.Span);
                break;
            case OutputStatement output:
                Emit(new OutputInstruction(output.Value, output.AppendsNewLine, output.Span));
                break;
            case IfStatement branch:
                LowerIf(branch);
                break;
            case WhileStatement loop:
                LowerWhile(loop);
                break;
            case ForStatement loop:
                LowerFor(loop);
                break;
            case BreakStatement:
                LowerLoopControl(ControlKind.Break, statement.Span);
                break;
            case ContinueStatement:
                LowerLoopControl(ControlKind.Continue, statement.Span);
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
            EmitUpdate(assignment.Target, compound, value, assignment.Span);
        }
        else
        {
            Emit(new AssignInstruction(assignment.Target.Name, value, assignment.Span));
        }
    }

    /// <summary>Emits target = target op operand.</summary>
    private void EmitUpdate(AssignmentTarget target, BinaryOperator op, Expression operand, SourceSpan span)
    {
        var current = new NameExpression(target.Name, target.Span);
        Emit(new AssignInstruction(target.Name, new BinaryExpression(op, current, operand, span), span));
    }

    /// <returns>The index of the new instruction, so that a jump target can be filled in later.</returns>
    private int Emit(Instruction instruction)
    {
        _instructions.Add(instruction);
        return _instructions.Count - 1;
    }

    // Temporary: removed as Milestones 8 and 9 add these features to the interpreter.
    private void NotYet(string feature, SourceSpan span) =>
        _diagnostics.Report(DiagnosticCodes.NotExecutableYet,
            $"{feature} can be checked, but this version cannot run it yet.", span);
}
