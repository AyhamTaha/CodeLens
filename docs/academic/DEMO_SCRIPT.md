# Demonstration script (about eleven minutes)

`DemoScriptTests` performs the scenes below in Edge, in one tab and in this order, and checks
what each should show. It does not replace rehearsing: practise aloud with a clock. If time is
short, leave out scenes 7 and 8.

## Before you start

```powershell
dotnet run --project src/CodeLens.Web
```

Open the address it prints. Use a wide window. Check that the speed is **Normal**. Have a second
terminal ready with the project folder, in case you are asked to run the tests.

## 0. Opening (30 seconds)

Say: "CodeLens shows what a Java program does, one step at a time. It is written in C#, and it
interprets a first-course subset of Java inside the browser. No server runs the student's code."

## 1. Stepping through a search (1 minute 30)

1. Open **Examples and exercises** and choose **Finding the largest value**.
2. Press **Next step** six times. Show: the highlighted line, the memory table, the array in the
   heap with the cell that was read, and "checked the if condition: it is true".
3. Press **Next step** once more: "changed largest from 12 to 45".
4. Press **Previous**: `largest` is 12 again.

Explain: every state is kept and never changed, so going back is only moving a cursor.

## 2. The call stack (1 minute 30)

1. Choose **A method that calls itself**.
2. Press **Next step** eight times: five frames, `main` at the bottom and four `factorial`, each
   with its own `n`. The sentence says "called factorial(n = 1)".
3. Press twice more: "returned 1 from factorial", and one frame has gone.
4. Press three more times: "returned 24 from factorial". Show **How it was worked out**:
   `4 * 6`.

Explain: the stack is a list inside the program's state, so recursion in the Java program never
makes the interpreter itself recurse. After a return the waiting line is run again, and the value
already returned is remembered.

## 3. Two names, one array (1 minute)

1. Choose **Two names, one array**.
2. Press **Next step** four times: "changed b[0] from 1 to 10. a refers to the same array."
3. Press twice more, inside `addOne`: "main: a and main: b refer to the same array."
4. Press eight more times, to the end. The last line printed `false`: "These are two arrays,
   whatever their elements."

Explain: a variable of an array type holds a reference. Passing it copies the reference.

## 3b. Rows of a table (1 minute)

1. Choose **A table of rows**.
2. Press **Next step** three times: "row refers to that row itself". In the heap, `marks` is an
   `int[2][]` whose cells are `#2` and `#3`, and row `#2` is "used by row, marks[0]".

Explain: a two-dimensional array is an array of references to rows. Each row is an object of its
own, so rows may have different lengths.

## 4. A runtime error (1 minute)

1. Choose **One step past the end**. Set the speed to **Fast** and press **Run**.
2. It stops: "Index 3 is outside the array 'a' of length 3."
3. Press **Previous**: `i` is 3, and the problem list is gone.

Explain: the failing step changes nothing, and the mistake is data, not a crash.

## 5. Input (1 minute)

1. Choose **Ask and answer** and press **Run**.
2. Type `Sam`, press Enter.
3. For the age press Enter on the empty box: Java keeps waiting.
4. Type `19`: the output ends "Sam will be 20 next year."

Explain: waiting is a state; nothing is blocked while the program waits. As in Java, a word that
is not a number would stop the program with InputMismatchException.

## 6. A checked exercise (1 minute 30)

1. Choose **Even or odd** and press **Check my solution** without writing anything:
   "0 of 4 checks passed." Show expected output beside yours.
2. Under the comment, write:

```java
if (n % 2 == 0) {
    System.out.println("even");
} else {
    System.out.println("odd");
}
```

3. Press **Check my solution**: "All 4 checks passed."

4. Open **Examples and exercises**: **Even or odd** now says **Solved**, and below are twelve
   challenges in three levels, "0 of 12 solved". Close the list.

Explain: the same interpreter runs the program once for each case and compares the printed
lines. Passing the checks does not prove a program right for every input.

## 7. A mistake found before running (30 seconds)

Replace the code with:

```java
public class Main { public static void main(String[] args) {
int total = 0;
totl += 1;
} }
```

Press **Next step**: "Did you mean 'total'?"

Explain: lexer, parser and semantic analyzer run first; the suggestion uses edit distance.

## 8. Limits and safety (1 minute)

```java
public class Main { public static void main(String[] args) {
String s = "ab";
while (true) {
    s += s;
}
} }
```

Press **Run**: it stops because the text would be longer than 1,000 characters.

```java
public class Main { public static void main(String[] args) {
System.out.println("<img src=x onerror=alert(1)>");
} }
```

Press **Next step** twice. The output shows the characters; no image and no script appear.

Explain: every resource a program can grow has a limit. Razor encodes text, nothing the student
types is evaluated by the browser, and a content security policy forbids inline scripts as a
second line of defence.

## Closing (30 seconds)

Show the **Language guide**, then say what CodeLens is not: it is a subset of Java, not a Java
compiler. There are no classes of your own or objects, no `long` or `float`, and no libraries
beyond what the guide lists.

## If something goes wrong

| Problem | Do |
|---|---|
| The page does not load | check the terminal; run the command again and reload |
| Replacing code is questioned | choose **Replace my code** |
| A run is going and you want to talk | **Pause**, or Ctrl+Enter |
| No browser at all | walk through [EXECUTION_TRACES.md](EXECUTION_TRACES.md) |
