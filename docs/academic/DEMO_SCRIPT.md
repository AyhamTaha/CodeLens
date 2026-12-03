# Demonstration script (about eight minutes)

`DemoScriptTests` performs the six scenes below in Edge and checks what each should show. It
does not replace rehearsing: practise it aloud with a clock.

## Before you start

```powershell
dotnet run --project src/CodeLens.Web
```

Open the address it prints. Use a wide window. Check that the speed is **Normal**. Have a second
terminal ready with the project folder, in case you are asked to run the tests.

## 0. Opening (30 seconds)

Say: "CodeLens shows what a Java program does, one step at a time. It is written in C#, and it
interprets a first-course subset of Java inside the browser. No server runs the student's code."

## 1. Stepping through a search (2 minutes)

1. Open **Examples and exercises** and choose **Finding the largest value**.
2. Press **Next step** six times. Show: the highlighted line, the memory table, the dashed array
   cell that was read, and the sentence "checked the if condition: it is true".
3. Press **Next step** once more: "changed largest from 12 to 45".
4. Press **Previous**: `largest` is 12 again.

Explain: every state is kept and never changed, so going back is only moving a cursor.

## 2. A runtime error (1 minute 30)

1. Choose **One step past the end**. Set the speed to **Fast** and press **Run**.
2. It stops: "Index 3 is outside the array 'a' of length 3."
3. Press **Previous**: `i` is 3, and the problem list is gone.

Explain: the failing step changes nothing, and the mistake is data, not a crash.

## 3. Input (1 minute 30)

1. Choose **Ask and answer** and press **Run**.
2. Type `Sam`, press Enter.
3. For the age press Enter on the empty box: Java keeps waiting.
4. Type `19`: the output ends "Sam will be 20 next year."

Explain: waiting is a state; nothing is blocked while the program waits. As in Java, a word that
is not a number would stop the program with InputMismatchException.

## 4. A mistake found before running (1 minute)

Replace the code with:

```java
public class Main { public static void main(String[] args) {
int total = 0;
totl += 1;
} }
```

Press **Next step**: "Did you mean 'total'?"

Explain: lexer, parser and semantic analyzer run first; the suggestion uses edit distance.

## 5. Limits (45 seconds)

```java
public class Main { public static void main(String[] args) {
String s = "ab";
while (true) {
    s += s;
}
} }
```

Press **Run**: it stops because the text would be longer than 1,000 characters.

Explain: every resource a program can grow has a limit that is checked first.

## 6. Text stays text (45 seconds)

```java
public class Main { public static void main(String[] args) {
System.out.println("<img src=x onerror=alert(1)>");
} }
```

Press **Next step** twice. The output shows the characters; no image and no script appear.

Explain: Razor encodes text, nothing is evaluated by the browser, and a content security policy
forbids inline scripts as a second line of defence.

## Closing (30 seconds)

Show the **Language guide**, then say what it cannot do yet: no methods of your own, no objects;
it is a subset of Java, not a Java compiler.

## If something goes wrong

| Problem | Do |
|---|---|
| The page does not load | check the terminal; run the command again and reload |
| Replacing code is questioned | choose **Replace my code** |
| A run is going and you want to talk | **Pause**, or Ctrl+Enter |
| No browser at all | walk through [EXECUTION_TRACES.md](EXECUTION_TRACES.md) |
