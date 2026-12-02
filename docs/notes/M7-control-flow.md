# Study notes, Milestone 7: control flow

## Purpose

Run `if`, `while`, `for`, `break` and `continue` while keeping stepping and Previous exact.

## The idea: control flow is just changing a number

The compiled program is a list and the state holds an index into it. Decisions and repetition
are instructions that set that index.

| Source | Becomes |
|---|---|
| `if (c) A else B` | `Branch c else→L1`, scope(A), `Jump L2`, L1: scope(B), L2: |
| `while (c) A` | L0: `Branch c else→L1`, scope(A), `Jump L0`, L1: |
| `for (i; c; u) A` | open scope, i, L0: `Branch c else→L1`, scope(A), L2: u, `Jump L0`, L1: close scope |
| `break` | close inner scopes, go to the loop's exit |
| `continue` | close inner scopes, go to L2 (`for`) or L0 (`while`) |

## Backpatching

When the compiler emits a forward jump it does not yet know the target. It emits a placeholder,
remembers its index, compiles the block, then replaces the placeholder. `break` and `continue`
are collected in a `LoopContext` on a stack, so they always belong to the innermost loop.

## Visible and silent instructions

A student should see one meaningful action per click. Opening and closing scopes and
unconditional jumps are silent: they run at the start of the next step.

Why at the start and not at the end? For `if (true) { int a = 1; }`, closing the block
immediately would create and destroy `a` within one click.

## Why a program cannot freeze the page

1. Every cycle contains a `Branch`, which is visible, so each repetition costs at least one step.
2. At most 5,000 steps run (`CL4006`).
3. Because of point 1, the silent run between two steps cannot cycle.

`for (;;) { }` shows why point 1 matters: without its always-true branch it would be only silent
instructions, and the limit would never be checked.

## Scopes while running

`Scopes` is a stack. A block pushes a scope and pops it when left, so its variables disappear and
are new (and unassigned) in the next round. A `for` loop has two: one for the header variable,
which survives the rounds, and one for the body.

## Complexity

| Operation | Cost |
|---|---|
| Compile | O(n) instructions for source of size n; each jump is patched once |
| One step | expression evaluation with variable lookups of O(depth × log v), plus silent work proportional to nesting depth |
| Finding the next line | follows silent instructions only |
| History | at most 5,002 states with shared structure |

## Trade-offs and limitations

- `break` and `continue` close scopes themselves, instead of using several silent instructions,
  so that the student sees each as one step.
- In a finished program, variables of the last blocks may still be shown.
- At the fixed Run speed, reaching the step limit takes about 50 minutes; a speed control is
  later polish.
- Explanations say whether a condition was true, not the values inside it.

## Questions a professor might ask

**How do you detect infinite loops?** We do not: that is the halting problem, which cannot be
solved in general. We limit the number of steps and report a *probable* endless loop.

**How does Previous work across a closed block?** The earlier state still holds the scope. States
are immutable, so closing a block in a later state does not affect it.

**How do you know `break` leaves the right loop?** The compiler keeps a stack of loops while
lowering; a `break` is recorded in the loop on top.
