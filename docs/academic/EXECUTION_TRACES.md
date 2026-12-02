# Execution traces

Written by `ExecutionTraceTests` from real runs; do not edit it by hand. The "What happened"
column is the sentence the application shows. Memory is shown after the step.

## 1. A for loop

A loop is only conditions and jumps. The loop variable lives in a scope of its own.

```
1  int total = 0;
2  for (int i = 1; i <= 2; i++) {
3      total += i;
4  }
5  print(total);
```

The compiled instructions. Scope and jump instructions are silent: they are not steps.

| # | Line | Instruction |
|---|---|---|
| 0 | 1 | declare `int total = 0;` |
| 1 | 2 | open scope (ForLoop) |
| 2 | 2 | declare `int i = 1` |
| 3 | 2 | test `i <= 2`; if false go to 9 |
| 4 | 2 | open scope (ForBody) |
| 5 | 3 | assign `total += i;` |
| 6 | 2 | close scope |
| 7 | 2 | assign `i++` |
| 8 | 2 | jump to 3 |
| 9 | 2 | close scope |
| 10 | 5 | output `print(total);` |

| Step | What happened | Memory | Output so far |
|---|---|---|---|
| 0 | The program was checked and is ready. Line 1 runs next. |  |  |
| 1 | Line 1 declared int total with the value 0. Line 2 runs next. | total = 0 |  |
| 2 | Line 2 declared int i with the value 1. Line 2 runs next. | total = 0, i = 1 |  |
| 3 | Line 2 checked the for condition: it is true, so the loop body runs. Line 3 runs next. | total = 0, i = 1 |  |
| 4 | Line 3 changed total from 0 to 1. Line 2 runs next. | total = 1, i = 1 |  |
| 5 | Line 2 changed i from 1 to 2. Line 2 runs next. | total = 1, i = 2 |  |
| 6 | Line 2 checked the for condition: it is true, so the loop body runs. Line 3 runs next. | total = 1, i = 2 |  |
| 7 | Line 3 changed total from 1 to 3. Line 2 runs next. | total = 3, i = 2 |  |
| 8 | Line 2 changed i from 2 to 3. Line 2 runs next. | total = 3, i = 3 |  |
| 9 | Line 2 checked the for condition: it is false, so the loop ends. Line 5 runs next. | total = 3, i = 3 |  |
| 10 | Line 5 printed "3" and ended the output line. The program has finished. | total = 3 | 3 |

## 2. Searching an array

The if inside the loop is checked every round, and runs its block only sometimes.

```
1  int[] values = { 3, 9, 4 };
2  int largest = values[0];
3  for (int i = 1; i < values.Length; i++) {
4      if (values[i] > largest) {
5          largest = values[i];
6      }
7  }
8  print(largest);
```

| Step | What happened | Memory | Output so far |
|---|---|---|---|
| 0 | The program was checked and is ready. Line 1 runs next. |  |  |
| 1 | Line 1 declared int[] values with 3 elements: { 3, 9, 4 }. Line 2 runs next. | values = { 3, 9, 4 } |  |
| 2 | Line 2 declared int largest with the value 3. Line 3 runs next. | values = { 3, 9, 4 }, largest = 3 |  |
| 3 | Line 3 declared int i with the value 1. Line 3 runs next. | values = { 3, 9, 4 }, largest = 3, i = 1 |  |
| 4 | Line 3 checked the for condition: it is true, so the loop body runs. Line 4 runs next. | values = { 3, 9, 4 }, largest = 3, i = 1 |  |
| 5 | Line 4 checked the if condition: it is true, so its block runs. Line 5 runs next. | values = { 3, 9, 4 }, largest = 3, i = 1 |  |
| 6 | Line 5 changed largest from 3 to 9. Line 3 runs next. | values = { 3, 9, 4 }, largest = 9, i = 1 |  |
| 7 | Line 3 changed i from 1 to 2. Line 3 runs next. | values = { 3, 9, 4 }, largest = 9, i = 2 |  |
| 8 | Line 3 checked the for condition: it is true, so the loop body runs. Line 4 runs next. | values = { 3, 9, 4 }, largest = 9, i = 2 |  |
| 9 | Line 4 checked the if condition: it is false, so its block is skipped. Line 3 runs next. | values = { 3, 9, 4 }, largest = 9, i = 2 |  |
| 10 | Line 3 changed i from 2 to 3. Line 3 runs next. | values = { 3, 9, 4 }, largest = 9, i = 3 |  |
| 11 | Line 3 checked the for condition: it is false, so the loop ends. Line 8 runs next. | values = { 3, 9, 4 }, largest = 9, i = 3 |  |
| 12 | Line 8 printed "9" and ended the output line. The program has finished. | values = { 3, 9, 4 }, largest = 9 | 9 |

## 3. Input, refused and then accepted

Waiting is a state, not a blocked program. A refused answer does not count as a step.

```
1  int n = readInt();
2  print(n * n);
```

| Step | What happened | Memory | Output so far |
|---|---|---|---|
| 0 | The program was checked and is ready. Line 1 runs next. |  |  |
| 0 | Line 1 is waiting for input. Type a whole number for n in the Input panel, then press Send. |  |  |
| 0 | Typed `ten`. That input was not accepted: "ten" is not a whole number. Line 1 is still waiting. Type a whole number for n in the Input panel, then press Send. |  |  |
| 1 | Typed `4`. Line 1 read the input and declared int n with the value 4. Line 2 runs next. | n = 4 |  |
| 2 | Line 2 printed "16" and ended the output line. The program has finished. | n = 4 | 16 |

## 4. A runtime error

The failing step changes nothing, so Previous shows the moment before it.

```
1  int[] a = { 1, 2 };
2  for (int i = 0; i <= a.Length; i++) {
3      print(a[i]);
4  }
```

| Step | What happened | Memory | Output so far |
|---|---|---|---|
| 0 | The program was checked and is ready. Line 1 runs next. |  |  |
| 1 | Line 1 declared int[] a with 2 elements: { 1, 2 }. Line 2 runs next. | a = { 1, 2 } |  |
| 2 | Line 2 declared int i with the value 0. Line 2 runs next. | a = { 1, 2 }, i = 0 |  |
| 3 | Line 2 checked the for condition: it is true, so the loop body runs. Line 3 runs next. | a = { 1, 2 }, i = 0 |  |
| 4 | Line 3 printed "1" and ended the output line. Line 2 runs next. | a = { 1, 2 }, i = 0 | 1 |
| 5 | Line 2 changed i from 0 to 1. Line 2 runs next. | a = { 1, 2 }, i = 1 | 1 |
| 6 | Line 2 checked the for condition: it is true, so the loop body runs. Line 3 runs next. | a = { 1, 2 }, i = 1 | 1 |
| 7 | Line 3 printed "2" and ended the output line. Line 2 runs next. | a = { 1, 2 }, i = 1 | 1 / 2 |
| 8 | Line 2 changed i from 1 to 2. Line 2 runs next. | a = { 1, 2 }, i = 2 | 1 / 2 |
| 9 | Line 2 checked the for condition: it is true, so the loop body runs. Line 3 runs next. | a = { 1, 2 }, i = 2 | 1 / 2 |
| 10 | Line 3 stopped the program: Index 2 is outside the array 'a' of length 2. Memory and output show the moment before it. Use Previous to look back. | a = { 1, 2 }, i = 2 | 1 / 2 |
