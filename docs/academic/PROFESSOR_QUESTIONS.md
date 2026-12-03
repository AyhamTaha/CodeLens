# Likely questions, with answers

> **Not yet rewritten for Java.** This describes the version before the move to Java (commit
> `f93df9f`). It is rewritten in stage J7 of the [plan](../JAVA_PLAN.md).

## Design

**Why write an interpreter instead of running real C#?**
Running C# would need a compiler in the browser or on a server, would execute arbitrary code,
and could not easily stop after each step with the memory visible. Our own interpreter gives
exact control of every step and can do nothing we did not write. The price is a small language.

**Is this a compiler or an interpreter?**
Both stages exist. The compiler turns the syntax tree into our own instruction list; the
interpreter executes that list. Nothing becomes machine code or .NET code.

**Why compile before interpreting?**
Where the program is becomes one number, the instruction pointer. Pausing, replaying and waiting
for input then need no suspended recursive calls.

**Why Blazor WebAssembly?**
The application is C#, student code stays in the student's browser, stepping needs no network,
and the result is static files. The cost is a larger first download.

## Language concepts

**What kind of typing does the language have?**
Static and strong: every variable has a declared type, checked before running. The one implicit
conversion is `int` to `double`.

**How is operator precedence implemented?**
One parsing method per level, lowest first; each calls the next tighter level. Equal levels
associate to the left in a loop.

**What are the scope rules?**
A block opens a scope. A name is visible from its declaration to the end of its block. A name
that is already visible cannot be declared again (no shadowing). A `for` header has its own
scope around the body.

**What is `a || b` when `a` is true and `b` divides by zero?**
`true`. The right side is not evaluated (short circuit).

**What does `7 / 2` give?**
3, because both are `int`. `7 / 2.0` gives 3.5.

**What about overflow?**
It is an error. `int` arithmetic is done in 64 bits and checked; a `double` result that is not
finite is refused.

## Data structures and complexity

**How does Previous work, and what does it cost?**
All states are stored; Previous moves a cursor, O(1). States are immutable and share unchanged
parts, so a step stores little more than what changed. There are at most 5,000 steps.

**Is a limit on steps enough to limit memory?**
No, and the final review showed it: a loop creating long texts reached about 368 MB on desktop
.NET. Now the characters stored by all steps are added up and limited to 1,000,000; the same
kind of program stops at about 2 MB.

**Which data structure holds variables?**
A list of scopes; each has an immutable list (declaration order) and an immutable dictionary
(name to position). Lookup walks from the innermost scope, O(depth).

**Which algorithms are worth naming?**
Recursive descent parsing, backpatching of jumps, a stack of symbol tables, Levenshtein edit
distance by dynamic programming (O(a x b) time, O(b) memory), tree-walking evaluation.

**What is the complexity of compiling a program?**
Linear in its length for lexing, parsing and code generation; type checking multiplies by the
scope depth, which is limited to a constant.

## Safety

**What stops an endless loop from freezing the page?**
A limit of 5,000 steps. Every loop passes through a test instruction, which is a counted step,
so no loop can spin silently. Run also waits between steps.

**Can a student run harmful code?**
The language cannot name a file, a network address or a .NET type. The interpreter executes only
our instructions. Output is shown as text, and a content security policy forbids inline script.

**Is it completely secure?**
No such claim. Steps, array length, text length, output and stored text are limited, but memory
itself is not measured while running, and there has been no independent audit. A student's
program runs only in that student's own tab.

## Process and testing

**How do you know it works?**
Automated tests at three levels, written mostly before the code for the engine; the counts are
in [TESTING_SUMMARY.md](TESTING_SUMMARY.md). Documents such as the error catalogue and the
traces are produced from real runs and fail the tests when they go out of date.

**Did the tests find anything?**
Yes. The final review found that Reset was disabled after stepping back to the start, that very
long text could flood a message or widen a phone screen, and that the history had no limit on
size. All four are fixed.

**What would you do next?**
Functions with a call stack, because that is the largest concept the language leaves out.

**Did you use AI?**
Answer truthfully and according to your course rules: the project was developed with an AI
assistant. Be ready to open any file named here and explain it.
