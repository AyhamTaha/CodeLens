# J4: methods, the call stack and the heap

## Purpose

Methods and references are where beginners lose track: which `n` is this, where did the line go,
why did my array change? J4 runs `static` methods and recursion, and draws the two places where
data lives: a call stack of variables and a heap of objects.

## Design

| Part | Responsibility |
|---|---|
| `Parser` | method declarations, calls, `return` |
| `SemanticAnalyzer.Methods` | one name per method, argument count and types, each method's own scopes |
| `FlowAnalyzer` | a method with a type returns on every path |
| `Compiler` | one instruction list per method |
| `ExpressionEvaluator` | stops at a call that has no value yet |
| `Interpreter.Calls` | pushes and pops frames |
| `HeapViewBuilder`, `MemoryPanel`, `HeapPanel` | draw the stack and the heap |

## The hard part: a call in the middle of an expression

`int b = square(a) + 1;` cannot finish in one step: the student must walk through `square`. A
recursive interpreter would simply call itself, but then its position would be on the C# call
stack, where it cannot be saved for **Previous**.

Instead:

1. The evaluator reaches `square(a)` and stops, saying "this call is needed, with argument 3".
2. The interpreter saves a **frame**: whose code, its variables, which instruction.
3. The method runs, one step at a time.
4. `return` pops the frame and runs the **same instruction again**, now knowing `square(a)` is 9.

Running a line twice is only correct if everything that happened before the call gives the same
result the second time. A method cannot change its caller's variables, but it can change an
array, so array elements read before the call are remembered too. Input and output cannot happen
inside an expression, so nothing is printed or read twice.

## Data structures

- **Call stack**: an immutable list of `CallFrame`. Push and pop make a new state and share the
  rest.
- **Heap**: an immutable list of arrays; a reference is a position in it. Chosen over object
  identity because a state must stay unchanged when a later step writes to an array.
- **Known values**: a short list of (syntax node, value). Nodes are compared by identity.
- **String pool**: a dictionary in the checker, so equal constant text is one object.

## Cost

| Operation | Cost |
|---|---|
| call | O(p) for p parameters, plus O(log d) to add a frame at depth d |
| return | O(log d), then the caller's instruction is evaluated again |
| a line with k calls | evaluated k + 1 times, so O(k²) work in the worst case; k is small |
| element write | O(log a + log n) for a arrays of n elements |
| drawing the heap | O(variables + elements) |

## Trade-offs

- Running the instruction again is simple and keeps expressions as trees. The alternative,
  compiling expressions to a value stack, makes a resume free but changes the whole interpreter
  and makes the "how it was worked out" panel harder.
- The heap is never collected. At most 5,000 steps can run, so it stays bounded, and the interface
  hides arrays nobody can reach.
- 100 waiting calls is far fewer than Java allows. It keeps the stack readable and finds endless
  recursion quickly.

## Limits

No overloading, no `static` fields, no classes of your own; only `main` reads input; `new` arrays
only in declarations and assignments. The full list is in section 8 of the
[specification](../JAVA_SPECIFICATION.md#8-differences-from-java) and awaits approval.

## Questions a professor may ask

- *What is on the stack and what is in the heap?* Variables are in frames; arrays are in the heap;
  a variable of an array type holds the number of one.
- *Does Java pass arrays by reference?* Java passes everything by value. For an array the value is
  a reference, so the method can change the array but cannot make the caller's variable point
  elsewhere. The example "Two names, one array" shows the first half; assigning to the parameter
  inside a method shows the second.
- *Why is `a == b` false for two equal texts?* `==` asks whether they are one object. Use
  `equals` to compare characters.
- *How does Previous work inside a recursion?* The whole call stack is part of the immutable
  state, so going back is reading an older state.
