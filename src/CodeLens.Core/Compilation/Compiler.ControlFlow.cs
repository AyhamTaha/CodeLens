using CodeLens.Core.Diagnostics;
using CodeLens.Core.Execution;
using CodeLens.Core.Semantics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Compilation;

/// <summary>
/// Turns blocks, if and loops into jumps. A jump forward is emitted before its target is known
/// and is filled in afterwards (backpatching).
/// Every cycle passes through a Branch or a ForEach, so a loop can never repeat without taking a step.
/// </summary>
public sealed partial class Compiler
{
    private const int Unknown = -1;

    private readonly Stack<LoopContext> _loops = new();
    private int _scopeDepth;

    private void LowerBlock(BlockStatement block, ScopeKind kind)
    {
        OpenScope(kind, block.Span);
        foreach (var statement in block.Statements)
        {
            Lower(statement);
        }

        CloseScope(block.Span);
    }

    private void OpenScope(ScopeKind kind, SourceSpan span)
    {
        Emit(new EnterScopeInstruction(kind, span));
        _scopeDepth++;
    }

    private void CloseScope(SourceSpan span)
    {
        Emit(new ExitScopeInstruction(span));
        _scopeDepth--;
    }

    private void LowerIf(IfStatement statement)
    {
        var branch = Emit(new BranchInstruction(ControlKind.If, statement.Condition, Unknown,
            statement.Condition.Span));
        LowerBlock(statement.Then, ScopeKind.IfBlock);

        if (statement.Else is null)
        {
            PatchFalseTarget(branch);
            return;
        }

        var skipElse = Emit(new JumpInstruction(Unknown, statement.Span));
        PatchFalseTarget(branch);

        if (statement.Else is BlockStatement block)
        {
            LowerBlock(block, ScopeKind.ElseBlock);
        }
        else
        {
            Lower(statement.Else); // else if
        }

        _instructions[skipElse] = new JumpInstruction(_instructions.Count, statement.Span);
    }

    private void LowerWhile(WhileStatement statement)
    {
        var test = Emit(new BranchInstruction(ControlKind.While, statement.Condition, Unknown,
            statement.Condition.Span));

        var loop = LowerLoopBody(statement.Body, ScopeKind.WhileBody);
        Emit(new JumpInstruction(test, statement.Span));

        PatchFalseTarget(test);
        PatchLoopControls(loop, continueTarget: test, breakTarget: _instructions.Count);
    }

    private void LowerDoWhile(DoWhileStatement statement)
    {
        var start = _instructions.Count;
        var loop = LowerLoopBody(statement.Body, ScopeKind.DoBody);

        // The test comes after the body: true jumps back to the start, false falls past the jump.
        var test = Emit(new BranchInstruction(ControlKind.DoWhile, statement.Condition, Unknown,
            statement.Condition.Span));
        Emit(new JumpInstruction(start, statement.Span));

        PatchFalseTarget(test);
        PatchLoopControls(loop, continueTarget: test, breakTarget: _instructions.Count);
    }

    /// <summary>
    /// The outer scope holds the loop's place in the array. The header opens the body scope itself,
    /// because the loop variable belongs to it.
    /// </summary>
    private void LowerForEach(ForEachStatement statement)
    {
        OpenScope(ScopeKind.ForLoop, statement.Span);

        var type = new TypeSymbol(statement.Type.Element, statement.Type.IsArray);
        var next = Emit(new ForEachInstruction(type, statement.Name, statement.Source, Unknown,
            statement.HeaderSpan));

        var loop = new LoopContext(_scopeDepth);
        _loops.Push(loop);
        _scopeDepth++;
        foreach (var inner in statement.Body.Statements)
        {
            Lower(inner);
        }

        CloseScope(statement.Body.Span);
        _loops.Pop();
        Emit(new JumpInstruction(next, statement.Span));

        // break arrives here. The header leaves the scope itself, in the step that finds no element.
        var broken = _instructions.Count;
        CloseScope(statement.Span);
        _instructions[next] = (ForEachInstruction)_instructions[next] with { ExitTarget = _instructions.Count };
        PatchLoopControls(loop, continueTarget: next, breakTarget: broken);
    }

    private void LowerFor(ForStatement statement)
    {
        OpenScope(ScopeKind.ForLoop, statement.Span);

        if (statement.Initializer is not null)
        {
            Lower(statement.Initializer);
        }

        var test = Emit(new BranchInstruction(ControlKind.For, statement.Condition, Unknown,
            statement.Condition?.Span ?? statement.Span));

        var loop = LowerLoopBody(statement.Body, ScopeKind.ForBody);
        var update = _instructions.Count;

        if (statement.Update is not null)
        {
            Lower(statement.Update);
        }

        Emit(new JumpInstruction(test, statement.Span));

        // False and break both arrive here, where the loop variables disappear.
        var exit = _instructions.Count;
        PatchFalseTarget(test);
        PatchLoopControls(loop, continueTarget: update, breakTarget: exit);
        CloseScope(statement.Span);
    }

    private LoopContext LowerLoopBody(BlockStatement body, ScopeKind kind)
    {
        var loop = new LoopContext(_scopeDepth);
        _loops.Push(loop);
        LowerBlock(body, kind);
        _loops.Pop();
        return loop;
    }

    private void LowerLoopControl(ControlKind kind, SourceSpan span)
    {
        // The type checker guarantees there is something to leave. continue passes any switch.
        var loop = kind == ControlKind.Continue ? _loops.First(context => !context.IsSwitch) : _loops.Peek();
        if (loop.IsSwitch)
        {
            kind = ControlKind.SwitchBreak;
        }

        var index = Emit(new LoopControlInstruction(kind, _scopeDepth - loop.ScopeDepth, Unknown, span));
        loop.Controls.Add(index);
    }

    private void PatchFalseTarget(int branch) =>
        _instructions[branch] = (BranchInstruction)_instructions[branch] with { FalseTarget = _instructions.Count };

    private void PatchLoopControls(LoopContext loop, int continueTarget, int breakTarget)
    {
        foreach (var index in loop.Controls)
        {
            var control = (LoopControlInstruction)_instructions[index];
            var target = control.Kind == ControlKind.Continue ? continueTarget : breakTarget;
            _instructions[index] = control with { Target = target };
        }
    }

    /// <summary>What break leaves: a loop, or a switch.</summary>
    /// <param name="ScopeDepth">Open scopes that stay open after leaving it.</param>
    private sealed record LoopContext(int ScopeDepth, bool IsSwitch = false)
    {
        public List<int> Controls { get; } = [];
    }
}
