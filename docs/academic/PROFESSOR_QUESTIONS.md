# Likely questions, with answers

## Design

**Why write an interpreter instead of running real Java?**
Running Java would need a Java compiler and virtual machine on a server or in the browser, would
execute arbitrary code, and could not easily stop after each step with the memory visible. Our own
interpreter gives exact control of every step and can do nothing we did not write. The price is
that only a subset of Java works.

**Why is it written in C# if it teaches Java?**
The language a tool is written in and the language it interprets are separate. CodeLens reads Java
as text with its own parser.

**How do you know it behaves like Java?**
A developer test runs programs written in this project with a real JDK 21 and with CodeLens and
compares the output, and checks that Java also refuses what CodeLens refuses for a Java rule. It
covers the programs we wrote, not every possible program.

**Is this a compiler or an interpreter?**
Both stages exist. The compiler turns the syntax tree into our own instruction list; the
interpreter executes that list. Nothing becomes machine code, bytecode or .NET code.

**Why compile before interpreting?**
Where the program is becomes one number, the instruction pointer. Pausing, replaying, waiting for
input and calling methods then need no suspended recursive calls.

**Why Blazor WebAssembly?**
The application is C#, student code stays in the student's browser, stepping needs no network,
and the result is static files. The cost is a larger first download.

## Language concepts

**What kind of typing is it?**
Static and strong: every variable has a declared type, checked before running. Java's implicit
widenings are allowed (`char` to `int` to `double`); narrowing needs a cast, except for a constant
that fits and in compound assignments.

**How is operator precedence implemented?**
One parsing method per level, lowest first; each calls the next tighter level. Equal levels
associate to the left in a loop.

**What is `a || b` when `a` is true and `b` divides by zero?**
`true`. The right side is not evaluated (short circuit).

**What do `7 / 2`, `2147483647 + 1` and `1.0 / 0` give?**
3; -2147483648, because `int` wraps around; `Infinity`. As in Java.

**What is definite assignment?**
Java refuses a read of a variable that might not have a value. `FlowAnalyzer` carries the set of
surely assigned variables along every path and intersects the sets where paths join.

**What happens on a method call?**
The arguments are evaluated, a frame with the caller's position and variables is pushed, and the
method starts with its own parameters. On return the frame is popped and the caller's line is
finished with the returned value.

**Is passing an array "by reference"?**
Java passes the reference by value. The method gets a copy of the reference to the same array, so
it can change elements, but assigning a new array to its parameter does not change the caller's
variable.

**Why is `"Sa" + "m" == "Sam"` true, but not with a variable?**
`==` compares objects. Text joined from constants is worked out when compiling and shares the
constant's object; text joined while running is a new object. `equals` compares characters.

**What is a two-dimensional array in Java?**
An array whose elements are references to other arrays. `new int[2][3]` makes three objects. Rows
may have different lengths, and `int[] row = g[0];` copies a reference, not the row.

**What does for-each copy?**
Each element into a new variable. Assigning to it leaves the array unchanged. If the element is a
row, the variable holds a reference to that row, so changing the row's elements is seen in the
table.

**In `a[0][0] += f(a)`, where `f` replaces row 0, where is the result stored?**
In the row that was there before `f` ran, because Java finds the row first. CodeLens keeps that
row while the method runs.

## Data structures and complexity

**How does Previous work, and what does it cost?**
All states are stored; Previous moves a cursor, O(1). States are immutable and share unchanged
parts, so a step stores little more than what changed. There are at most 5,000 steps.

**Is a limit on steps enough to limit memory?**
No, and a review showed it: with the earlier version, a loop creating long texts reached about
368 MB on desktop .NET. Now the characters stored by all steps are added up and limited to
1,000,000.

**Which data structure holds variables?**
A list of scopes; each has an immutable list (declaration order) and an immutable dictionary
(name to position). Lookup walks from the innermost scope, O(depth).

**Where are the call stack and the heap?**
Both are immutable lists inside the state. A variable of an array type holds the array's number in
the heap.

**What limits recursion?**
At most 100 waiting calls; then `StackOverflowError`. The interpreter itself never recurses for a
Java call.

**Which algorithms are worth naming?**
Recursive descent parsing, backpatching of jumps, a stack of symbol tables, data-flow analysis
with set intersection, Levenshtein edit distance by dynamic programming (O(a x b) time, O(b)
memory), tree-walking evaluation.

## Safety

**What stops an endless loop from freezing the page?**
A limit of 5,000 steps. Every loop passes through a test instruction, which is a counted step,
so no loop can spin silently. Run also waits between steps.

**Can a student run harmful code?**
The accepted subset cannot name a file, a network address or a .NET type. The interpreter executes
only our instructions. Output is shown as text, and a content security policy forbids inline
script.

**Can the solved marks be trusted?**
No. They are kept in the student's own browser and can be edited or cleared. They help a learner
keep track; they are not a grade.

**Is it completely secure?**
No such claim. Steps, array length, text length, output, stored text and call depth are limited,
but memory and time are not measured while running, and there has been no independent audit. A
student's program runs only in that student's own tab.

## Process and testing

**How do you know it works?**
Automated tests at three levels, written mostly before the code for the engine; the counts are in
[TESTING_SUMMARY.md](TESTING_SUMMARY.md). The error catalogue and the traces are produced from
real runs and fail the tests when they go out of date.

**Did the tests and reviews find anything?**
Yes. For example: the history had no limit on size; a recursion that made many arrays would have
drawn hundreds of thousands of cells; looking up values after a call took quadratic time. Each is
described in [REVIEW.md](REVIEW.md).

**Why did the project change from an invented language to Java?**
Students of the first programming course write Java, so what they step through should be Java.
The pipeline kept its shape; the rules of the language were changed.

**What would you do next?**
Classes and objects, which is the largest idea the subset leaves out, and exercises that follow
the real course topics.

**Did you use AI?**
Answer truthfully and according to your course rules: the project was developed with an AI
assistant. Be ready to open any file named here and explain it.
