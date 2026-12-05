# Execution traces

Written by `ExecutionTraceTests` from real runs; do not edit it by hand. The "What happened"
column is the sentence the application shows. Memory is shown after the step: the variables
(by method while a call is being run), then each array in the heap, by its number.

## 1. A for loop

A loop is only conditions and jumps. The loop variable lives in a scope of its own.

```
1  public class Main {
2      public static void main(String[] args) {
3          int total = 0;
4          for (int i = 1; i <= 2; i++) {
5              total += i;
6          }
7          System.out.println(total);
8      }
9  }
```

The compiled instructions. Scope and jump instructions are silent: they are not steps.

| # | Line | Instruction |
|---|---|---|
| 0 | 3 | declare `int total = 0;` |
| 1 | 4 | open scope (ForLoop) |
| 2 | 4 | declare `int i = 1` |
| 3 | 4 | test `i <= 2`; if false go to 9 |
| 4 | 4 | open scope (ForBody) |
| 5 | 5 | assign `total += i;` |
| 6 | 4 | close scope |
| 7 | 4 | assign `i++` |
| 8 | 4 | jump to 3 |
| 9 | 4 | close scope |
| 10 | 7 | output `System.out.println(total);` |

| Step | What happened | Memory | Output so far |
|---|---|---|---|
| 0 | The program was checked and is ready. Line 3 runs next. |  |  |
| 1 | Line 3 declared int total with the value 0. Line 4 runs next. | total = 0 |  |
| 2 | Line 4 declared int i with the value 1. Line 4 runs next. | total = 0, i = 1 |  |
| 3 | Line 4 checked the for condition: it is true, so the loop body runs. Line 5 runs next. | total = 0, i = 1 |  |
| 4 | Line 5 changed total from 0 to 1. Line 4 runs next. | total = 1, i = 1 |  |
| 5 | Line 4 changed i from 1 to 2. Line 4 runs next. | total = 1, i = 2 |  |
| 6 | Line 4 checked the for condition: it is true, so the loop body runs. Line 5 runs next. | total = 1, i = 2 |  |
| 7 | Line 5 changed total from 1 to 3. Line 4 runs next. | total = 3, i = 2 |  |
| 8 | Line 4 changed i from 2 to 3. Line 4 runs next. | total = 3, i = 3 |  |
| 9 | Line 4 checked the for condition: it is false, so the loop ends. Line 7 runs next. | total = 3, i = 3 |  |
| 10 | Line 7 printed "3" and ended the output line. The program has finished. | total = 3 | 3 |

## 2. Searching an array

The if inside the loop is checked every round, and runs its block only sometimes.

```
1  public class Main {
2      public static void main(String[] args) {
3          int[] values = { 3, 9, 4 };
4          int largest = values[0];
5          for (int i = 1; i < values.length; i++) {
6              if (values[i] > largest) {
7                  largest = values[i];
8              }
9          }
10          System.out.println(largest);
11      }
12  }
```

| Step | What happened | Memory | Output so far |
|---|---|---|---|
| 0 | The program was checked and is ready. Line 3 runs next. |  |  |
| 1 | Line 3 declared int[] values with 3 elements: { 3, 9, 4 }. Line 4 runs next. | values = array #1; #1 = { 3, 9, 4 } |  |
| 2 | Line 4 declared int largest with the value 3. Line 5 runs next. | values = array #1, largest = 3; #1 = { 3, 9, 4 } |  |
| 3 | Line 5 declared int i with the value 1. Line 5 runs next. | values = array #1, largest = 3, i = 1; #1 = { 3, 9, 4 } |  |
| 4 | Line 5 checked the for condition: it is true, so the loop body runs. Line 6 runs next. | values = array #1, largest = 3, i = 1; #1 = { 3, 9, 4 } |  |
| 5 | Line 6 checked the if condition: it is true, so its block runs. Line 7 runs next. | values = array #1, largest = 3, i = 1; #1 = { 3, 9, 4 } |  |
| 6 | Line 7 changed largest from 3 to 9. Line 5 runs next. | values = array #1, largest = 9, i = 1; #1 = { 3, 9, 4 } |  |
| 7 | Line 5 changed i from 1 to 2. Line 5 runs next. | values = array #1, largest = 9, i = 2; #1 = { 3, 9, 4 } |  |
| 8 | Line 5 checked the for condition: it is true, so the loop body runs. Line 6 runs next. | values = array #1, largest = 9, i = 2; #1 = { 3, 9, 4 } |  |
| 9 | Line 6 checked the if condition: it is false, so its block is skipped. Line 5 runs next. | values = array #1, largest = 9, i = 2; #1 = { 3, 9, 4 } |  |
| 10 | Line 5 changed i from 2 to 3. Line 5 runs next. | values = array #1, largest = 9, i = 3; #1 = { 3, 9, 4 } |  |
| 11 | Line 5 checked the for condition: it is false, so the loop ends. Line 10 runs next. | values = array #1, largest = 9, i = 3; #1 = { 3, 9, 4 } |  |
| 12 | Line 10 printed "9" and ended the output line. The program has finished. | values = array #1, largest = 9; #1 = { 3, 9, 4 } | 9 |

## 3. Input: one typed line, two reads

Waiting is a state, not a blocked program. An empty line is not an answer and not a step. What the first read leaves on the line is used by the second, which does not wait.

```
1  import java.util.Scanner;
2  
3  public class Main {
4      public static void main(String[] args) {
5          Scanner input = new Scanner(System.in);
6          int width = input.nextInt();
7          int height = input.nextInt();
8          System.out.println(width * height);
9      }
10  }
```

| Step | What happened | Memory | Output so far |
|---|---|---|---|
| 0 | The program was checked and is ready. Line 5 runs next. |  |  |
| 1 | Line 5 created the Scanner input. It reads the lines you type in the Input panel. Line 6 runs next. |  |  |
| 1 | Line 6 is waiting for input. Type a whole number for width in the Input panel, then press Send. |  |  |
| 1 | Typed ``. That input was not accepted: The line is empty, so Java keeps waiting. Line 6 is still waiting. Type a whole number for width in the Input panel, then press Send. |  |  |
| 2 | Typed `4 5`. Line 6 read "4" from your line (still on the line: " 5") and declared int width with the value 4. Line 7 runs next. | width = 4 |  |
| 3 | Line 7 took "5" from the line already typed, without waiting, and declared int height with the value 5. Line 8 runs next. | width = 4, height = 5 |  |
| 4 | Line 8 printed "20" and ended the output line. The program has finished. | width = 4, height = 5 | 20 |

## 4. A method that calls itself

Each call has its own n. The caller waits, and its line is finished after the call returns.

```
1  public class Main {
2      static int factorial(int n) {
3          if (n <= 1) {
4              return 1;
5          }
6          return n * factorial(n - 1);
7      }
8  
9      public static void main(String[] args) {
10          int result = factorial(3);
11          System.out.println(result);
12      }
13  }
```

| Step | What happened | Memory | Output so far |
|---|---|---|---|
| 0 | The program was checked and is ready. Line 10 runs next. |  |  |
| 1 | Line 10 called factorial(n = 3). factorial gets its own variables on top of the call stack, and line 10 waits. Line 3 runs next. | factorial: n = 3; main (waiting): no variables |  |
| 2 | Line 3 checked the if condition: it is false, so its block is skipped. Line 6 runs next. | factorial: n = 3; main (waiting): no variables |  |
| 3 | Line 6 called factorial(n = 2). factorial gets its own variables on top of the call stack, and line 6 waits. Line 3 runs next. | factorial: n = 2; factorial (waiting): n = 3; main (waiting): no variables |  |
| 4 | Line 3 checked the if condition: it is false, so its block is skipped. Line 6 runs next. | factorial: n = 2; factorial (waiting): n = 3; main (waiting): no variables |  |
| 5 | Line 6 called factorial(n = 1). factorial gets its own variables on top of the call stack, and line 6 waits. Line 3 runs next. | factorial: n = 1; factorial (waiting): n = 2; factorial (waiting): n = 3; main (waiting): no variables |  |
| 6 | Line 3 checked the if condition: it is true, so its block runs. Line 4 runs next. | factorial: n = 1; factorial (waiting): n = 2; factorial (waiting): n = 3; main (waiting): no variables |  |
| 7 | Line 4 returned 1 from factorial, whose variables are removed. Line 6 runs next. | factorial: n = 2; factorial (waiting): n = 3; main (waiting): no variables |  |
| 8 | Line 6 returned 2 from factorial, whose variables are removed. Line 6 runs next. | factorial: n = 3; main (waiting): no variables |  |
| 9 | Line 6 returned 6 from factorial, whose variables are removed. Line 10 runs next. |  |  |
| 10 | Line 10 declared int result with the value 6. Line 11 runs next. | result = 6 |  |
| 11 | Line 11 printed "6" and ended the output line. The program has finished. | result = 6 | 6 |

## 5. Two names, one array

Assigning an array variable, or passing it to a method, copies the reference and not the elements.

```
1  public class Main {
2      static void addOne(int[] values) {
3          values[0]++;
4      }
5  
6      public static void main(String[] args) {
7          int[] a = { 1, 2 };
8          int[] b = a;
9          addOne(b);
10          System.out.println(a[0]);
11      }
12  }
```

| Step | What happened | Memory | Output so far |
|---|---|---|---|
| 0 | The program was checked and is ready. Line 7 runs next. |  |  |
| 1 | Line 7 declared int[] a with 2 elements: { 1, 2 }. Line 8 runs next. | a = array #1; #1 = { 1, 2 } |  |
| 2 | Line 8 declared int[] b, referring to array #1, the same array as a. Line 9 runs next. | a = array #1, b = array #1; #1 = { 1, 2 } |  |
| 3 | Line 9 called addOne(values = array #1). addOne gets its own variables on top of the call stack, and line 9 waits. Line 3 runs next. | addOne: values = array #1; main (waiting): a = array #1, b = array #1; #1 = { 1, 2 } |  |
| 4 | Line 3 changed values[0] from 1 to 2. main: a and main: b refer to the same array. Line 4 runs next. | addOne: values = array #1; main (waiting): a = array #1, b = array #1; #1 = { 2, 2 } |  |
| 5 | Line 4 reached the end of addOne and returned to line 9. Line 10 runs next. | a = array #1, b = array #1; #1 = { 2, 2 } |  |
| 6 | Line 10 printed "2" and ended the output line. The program has finished. | a = array #1, b = array #1; #1 = { 2, 2 } | 2 |

## 6. A runtime error

The failing step changes nothing, so Previous shows the moment before it.

```
1  public class Main {
2      public static void main(String[] args) {
3          int[] a = { 1, 2 };
4          for (int i = 0; i <= a.length; i++) {
5              System.out.println(a[i]);
6          }
7      }
8  }
```

| Step | What happened | Memory | Output so far |
|---|---|---|---|
| 0 | The program was checked and is ready. Line 3 runs next. |  |  |
| 1 | Line 3 declared int[] a with 2 elements: { 1, 2 }. Line 4 runs next. | a = array #1; #1 = { 1, 2 } |  |
| 2 | Line 4 declared int i with the value 0. Line 4 runs next. | a = array #1, i = 0; #1 = { 1, 2 } |  |
| 3 | Line 4 checked the for condition: it is true, so the loop body runs. Line 5 runs next. | a = array #1, i = 0; #1 = { 1, 2 } |  |
| 4 | Line 5 printed "1" and ended the output line. Line 4 runs next. | a = array #1, i = 0; #1 = { 1, 2 } | 1 |
| 5 | Line 4 changed i from 0 to 1. Line 4 runs next. | a = array #1, i = 1; #1 = { 1, 2 } | 1 |
| 6 | Line 4 checked the for condition: it is true, so the loop body runs. Line 5 runs next. | a = array #1, i = 1; #1 = { 1, 2 } | 1 |
| 7 | Line 5 printed "2" and ended the output line. Line 4 runs next. | a = array #1, i = 1; #1 = { 1, 2 } | 1 / 2 |
| 8 | Line 4 changed i from 1 to 2. Line 4 runs next. | a = array #1, i = 2; #1 = { 1, 2 } | 1 / 2 |
| 9 | Line 4 checked the for condition: it is true, so the loop body runs. Line 5 runs next. | a = array #1, i = 2; #1 = { 1, 2 } | 1 / 2 |
| 10 | Line 5 stopped the program: ArrayIndexOutOfBoundsException: Index 2 is outside the array 'a' of length 2. Memory and output show the moment before it. Use Previous to look back. | a = array #1, i = 2; #1 = { 1, 2 } | 1 / 2 |
