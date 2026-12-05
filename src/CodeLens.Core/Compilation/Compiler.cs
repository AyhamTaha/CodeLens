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

    private readonly SemanticInfo _info;

    private Compiler(SemanticInfo info) => _info = info;

    public static CompileResult Compile(string source, ExecutionLimits? limits = null)
    {
        var checkedProgram = ProgramChecker.Check(source, limits);
        if (checkedProgram.HasErrors)
        {
            return new CompileResult(null, checkedProgram.Diagnostics);
        }

        var compiler = new Compiler(checkedProgram.Info);
        foreach (var statement in checkedProgram.Program.Statements)
        {
            compiler.Lower(statement);
        }

        var program = new CompiledProgram([.. compiler._instructions])
        {
            ConditionalTypes = checkedProgram.Info.ConditionalTypes
        };
        return new CompileResult(program, checkedProgram.Diagnostics);
    }

    private void Lower(Statement statement)
    {
        switch (statement)
        {
            case DeclarationStatement { Initializer: InputSource input } declaration:
                // The checker rejects input for a whole array, so this declares a single value.
                Emit(new ReadInputInstruction(declaration.Name, input.Method,
                    new TypeSymbol(declaration.Type.Element), null, declaration.NameSpan, declaration.Span));
                break;
            case AssignmentStatement { Value: InputSource input } assignment:
                Emit(new ReadInputInstruction(assignment.Target.Name, input.Method, null,
                    assignment.Target.Index, assignment.Target.Span, assignment.Span));
                break;
            case DiscardInputStatement discard:
                Emit(new ReadInputInstruction(null, discard.Input.Method, null, null, discard.Input.Span,
                    discard.Span));
                break;
            case CloseScannerStatement close:
                Emit(new CloseScannerInstruction(close.Scanner, close.Span));
                break;
            case DeclarationStatement { Type.IsArray: true } array:
                LowerArrayDeclaration(array);
                break;
            case DeclarationStatement declaration:
                Emit(new DeclareInstruction(declaration.Name, new TypeSymbol(declaration.Type.Element),
                    (Expression?)declaration.Initializer, declaration.Span));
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
            case DoWhileStatement loop:
                LowerDoWhile(loop);
                break;
            case SwitchStatement choice:
                LowerSwitch(choice);
                break;
            case ScannerStatement scanner:
                Emit(new CreateScannerInstruction(scanner.Name, scanner.Span));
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
            EmitStore(assignment.Target, value, assignment.Span);
        }
    }

    private void LowerArrayDeclaration(DeclarationStatement declaration)
    {
        var type = new TypeSymbol(declaration.Type.Element, IsArray: true);

        // The type checker guarantees one of these two initializers.
        var instruction = declaration.Initializer switch
        {
            NewArraySource created => new DeclareArrayInstruction(
                declaration.Name, type, created.Length, [], declaration.Span),
            ArrayListSource list => new DeclareArrayInstruction(
                declaration.Name, type, null, [.. list.Elements], declaration.Span),
            _ => throw new InvalidOperationException($"'{declaration.Name}' has no array initializer.")
        };

        Emit(instruction);
    }

    /// <summary>Emits target = target op operand. Reading an index twice is safe: it changes nothing.</summary>
    private void EmitUpdate(AssignmentTarget target, BinaryOperator op, Expression operand, SourceSpan span)
    {
        Expression current = target.Index is null
            ? new NameExpression(target.Name, target.Span)
            : new IndexExpression(target.Name, target.Index, target.Span);
        EmitStore(target, new BinaryExpression(op, current, operand, span), span);
    }

    private void EmitStore(AssignmentTarget target, Expression value, SourceSpan span) =>
        Emit(target.Index is null
            ? new AssignInstruction(target.Name, value, span)
            : new AssignElementInstruction(target.Name, target.Index, target.Span, value, span));

    /// <returns>The index of the new instruction, so that a jump target can be filled in later.</returns>
    private int Emit(Instruction instruction)
    {
        _instructions.Add(instruction);
        return _instructions.Count - 1;
    }
}
