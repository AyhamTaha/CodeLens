# Study notes, Milestone 8: arrays

## Purpose

Run one-dimensional arrays, show every element with its index, and mark what a step wrote and
read, forwards and backwards.

## What runs

| Source | Instruction |
|---|---|
| `int[] a = new int[n];` | `DeclareArrayInstruction` with a length expression |
| `int[] a = { 1, 2 };` | `DeclareArrayInstruction` with element expressions |
| `a[i] = e;` | `AssignElementInstruction` |
| `a[i] += e;`, `a[i]++` | `AssignElementInstruction` with the value `a[i] + e` |
| `a[i]`, `a.Length` in an expression | evaluated by `ExpressionEvaluator`, no new instruction |

## Important types

- `ArrayValue`: element type and an immutable list of elements.
- `Interpreter.Arrays.cs`: creates arrays and writes elements.
- `VariableChange.Index`: which element the step wrote; null for a plain variable.
- `ElementRead` and `ExecutionState.Reads`: which elements the step read, without repeats.
- `WorkspaceViewBuilder`: turns each array into cells marked written or read.

## Order of checks

Creating an array: evaluate the length, then check it is between 1 and 100 (`CL4008`), and only
then allocate. A student cannot request a huge amount of memory.

Writing an element: evaluate the index, check it (`CL4004`), then evaluate the new value, then
store. If anything fails, the state keeps the memory from before the step.

## Why arrays do not break Previous

The elements are in an `ImmutableList`. Writing an element returns a new list and leaves the old
one as it was, so earlier states in the history still show the old value. Nothing is copied back
or undone.

An in-place `int[]` would be simpler to write, but every state in the history would then point at
the same array and Previous would show the newest values. The alternative, copying the whole
array on each write, is correct but costs O(n) per write.

## Complexity

n is the length of one array (at most 100).

| Operation | Cost |
|---|---|
| Create an array | O(n) |
| Read an element | O(log n): the list is a balanced tree |
| Write an element | O(log n) new nodes, the rest is shared with the previous state |
| Draw the array panel | O(total number of elements in visible arrays) |
| History, worst case | at most one new array per step, so about 500,000 element slots (a bound, not measured) |

## Trade-offs and limitations

- A written or read element far to the right of a long array can be scrolled out of view; the
  panel does not scroll to it. The explanation and memory panel still name a written index.
- Several long arrays make a large page. The size is bounded, but speed was not measured.
- The memory panel lists only the first 8 elements; the array panel shows all of them.
- Arrays have one dimension, a fixed length, and cannot be assigned as a whole after creation
  (see the language specification).

## A bug found in the browser

A long array made the whole page scroll sideways. Each cell holds hidden text for screen readers,
positioned absolutely, and the scrolling strip was not positioned, so that text escaped it.
`position: relative` on the strip fixed it. The unit and component tests could not see this,
because they do not lay out the page.

## Questions a professor might ask

**What happens with `a[a.Length]`?** The index is checked before the element is touched. The run
stops with `CL4004`, which names the array, its length and the valid indexes, and Previous still
works.

**Is an array a value or a reference here?** The language has no way to copy an array variable or
pass it to a function, so the difference cannot be observed. Each variable holds its own
immutable value.

**Why record reads in the state?** The panel and explanations are pure functions of the state.
Recording reads there means the highlights are also correct after Previous.
