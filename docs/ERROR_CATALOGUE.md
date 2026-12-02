# Error catalogue

Every kind of problem CodeLens reports, with what it says. This file is written by
`ErrorCatalogueTests` from real runs of the engine; do not edit it by hand.

CL1xxx reading characters · CL2xxx grammar · CL3xxx names and types · CL4xxx while running

## CL1001: Power operator

```
int x = 2 ^ 2;
```

- Message: '^' cannot be used here.
- Suggestion: There is no power operator. Multiply instead, for example x * x.

## CL1001: Pascal-style assignment

```
x := 1;
```

- Message: ':' cannot be used here.
- Suggestion: Use = to assign.

## CL1002: Missing closing quote

```
print("a);
```

- Message: This text is missing its closing quote.
- Suggestion: Add " before the end of the line.

## CL1003: Unknown escape

```
print("a\q");
```

- Message: '\q' is not a known escape.
- Suggestion: Use \n, \t, \" or \\.

## CL1004: Unclosed comment

```
/* open
```

- Message: This comment is never closed.
- Suggestion: Add */ where the comment ends.

## CL1005: Huge number

```
print(99999999999999999999);
```

- Message: This number is too large.
- Suggestion: Use a smaller number.

## CL1006: Very long name

```
int aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa = 1;
```

- Message: Names can be at most 64 characters long.
- Suggestion: Use a shorter name.

## CL1007: Single quotes

```
print('a');
```

- Message: Single characters are not supported.
- Suggestion: Use double quotes to write text.

## CL1008: Program too long

```
//xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx ... (10002 characters)
```

- Message: The program is longer than 10,000 characters.
- Suggestion: Shorten the program.

## CL1009: Text literal too long

```
print("xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx ... (1011 characters)
```

- Message: Text can be at most 1,000 characters long.
- Suggestion: Use shorter text.

## CL2001: Missing semicolon

```
int x = 5
print(x);
```

- Message: Expected ';' here.
- Suggestion: End the statement with ;.

## CL2001: Condition without parentheses

```
int x = 5;
if x > 0 { }
```

- Message: Expected '(' here.
- Suggestion: Put it in parentheses, for example: if (x > 0) or print(x).

## CL2001: The word and

```
bool a = true;
if (a and a) { }
```

- Message: Expected ')' here.
- Suggestion: Write && for 'and'.

## CL2001: The word or

```
bool a = true;
if (a or a) { }
```

- Message: Expected ')' here.
- Suggestion: Write || for 'or'.

## CL2001: The word not

```
bool a = true;
if (not a) { }
```

- Message: Expected ')' here.
- Suggestion: Write ! for not.

## CL2001: = in a condition

```
int x = 1;
if (x = 1) { }
```

- Message: Expected ')' here.
- Suggestion: Use == to compare two values.

## CL2001: Missing )

```
if (true {
}
```

- Message: Expected ')' here.
- Suggestion: Check that every ( has a matching ).

## CL2001: Missing }

```
while (true) {
print(1);
```

- Message: Expected '}' here.
- Suggestion: Every { needs a matching }.

## CL2002: Square brackets for a list

```
int[] a = [1, 2];
```

- Message: Expected a value here.
- Suggestion: List the elements between { and }, for example { 1, 2 }.

## CL2002: =+ instead of +=

```
int x = 1;
x =+ 1;
```

- Message: Expected a value here.
- Suggestion: To add to a variable, write +=. The = comes second.

## CL2002: => instead of >=

```
int x = 1;
x => 3;
```

- Message: Expected a value here.
- Suggestion: Write >= or <=, with the = second.

## CL2002: Missing value

```
print(1 + );
```

- Message: Expected a value here.
- Suggestion: Write a number, some text, true, false or a variable name.

## CL2003: Extra }

```
}
```

- Message: '}' cannot start a statement.
- Suggestion: There is no { for this } to close.

## CL2003: Double semicolon

```
int x = 5;;
```

- Message: ';' cannot start a statement.
- Suggestion: Remove the extra ;.

## CL2003: else on its own

```
else { }
```

- Message: 'else' has no matching 'if'.
- Suggestion: Put else directly after the } of an if.

## CL2004: Body without braces

```
if (true)
    print(1);
```

- Message: Braces are required here.
- Suggestion: Put the body between { and }.

## CL2004: Semicolon after a condition

```
if (true); { }
```

- Message: Braces are required here.
- Suggestion: Remove the ; before the {.

## CL2004: The word then

```
if (1 == 1) then { }
```

- Message: Braces are required here.
- Suggestion: There is no 'then'. Write { directly after the ).

## CL2004: else with a condition

```
if (true) { } else (false) { }
```

- Message: Braces are required here.
- Suggestion: To test another condition, write else if (...).

## CL2005: Input inside a calculation

```
int s = readInt() + 1;
```

- Message: Input must be the whole right-hand side of '='.
- Suggestion: Read into a variable first, for example: int n = readInt();

## CL2006: var

```
var x = 1;
```

- Message: 'var' is not supported in CodeLens.
- Suggestion: Declare variables with int, double, bool or string.

## CL2006: Capital String

```
String s = "a";
```

- Message: 'String' is not a type in CodeLens.
- Suggestion: Write string, in small letters.

## CL2006: boolean

```
boolean b = true;
```

- Message: 'boolean' is not a type in CodeLens.
- Suggestion: Write bool, in small letters.

## CL2006: float

```
float f = 1.5;
```

- Message: 'float' is not supported in CodeLens.
- Suggestion: Use double for numbers with decimals.

## CL2006: foreach

```
foreach (int x in a) { }
```

- Message: 'foreach' is not supported in CodeLens.
- Suggestion: Use a for loop with an index: for (int i = 0; i < a.Length; i++).

## CL2006: Defining a function

```
def f()
```

- Message: 'def' is not supported in CodeLens.
- Suggestion: There are no functions. Write the statements directly.

## CL2006: Capital Print

```
Print(1);
```

- Message: Functions are not supported in CodeLens.
- Suggestion: Did you mean print? Capital letters matter.

## CL2006: println

```
println(1);
```

- Message: Functions are not supported in CodeLens.
- Suggestion: Use print(value); to write a line.

## CL2006: Capital ReadInt

```
int n = ReadInt();
```

- Message: Functions are not supported in CodeLens.
- Suggestion: Did you mean readInt? Capital letters matter.

## CL2006: ReadLine

```
int n = ReadLine();
```

- Message: Functions are not supported in CodeLens.
- Suggestion: Read into a variable, for example: int n = readInt();

## CL2006: elif

```
int x = 0;
if (x > 0) { } elif (x < 0) { }
```

- Message: 'elif' is not supported in CodeLens.
- Suggestion: Write else if, with a space.

## CL2006: Calling an unknown function

```
sqrt(4);
```

- Message: Functions are not supported in CodeLens.
- Suggestion: There are no functions. Write the statements directly.

## CL2006: Console.WriteLine

```
Console.WriteLine(1);
```

- Message: 'Console' is not supported in CodeLens.
- Suggestion: Use print(value); to write, and name = readString(); to read.

## CL2006: System.out.println

```
System.out.println(1);
```

- Message: 'System' is not supported in CodeLens.
- Suggestion: Use print(value); to write, and name = readString(); to read.

## CL2006: Length with parentheses

```
int[] a = { 1 };
print(a.Length());
```

- Message: '.Length' is not a function.
- Suggestion: Write a.Length without parentheses.

## CL2006: ToString

```
int x = 1;
print(x.ToString());
```

- Message: Only '.Length' is supported after a name.
- Suggestion: To turn a value into text, join it to text: "" + x

## CL2006: Commas in a for header

```
for (int i = 0, i < 3, i++) { }
```

- Message: Declare one variable per statement.
- Suggestion: Give each variable its own statement. The parts of a for header are separated by ;.

## CL2006: Cast

```
int x = (int) 2.5;
```

- Message: Casts are not supported in CodeLens.
- Suggestion: There are no casts. An int can be stored in a double directly.

## CL2006: Block on its own

```
{ print(1); }
```

- Message: A block on its own is not supported.
- Suggestion: Blocks belong to if, else, while or for.

## CL2006: Two-dimensional array

```
int[][] g;
```

- Message: Only one-dimensional arrays are supported.
- Suggestion: Use one pair of brackets, for example: int[] a

## CL2006: Brackets after the name

```
int a[] = new int[1];
```

- Message: The brackets go after the type, not after the name.
- Suggestion: For example: int[] a = new int[5];

## CL2006: ++ before the name

```
int x = 1;
++x;
```

- Message: '++' must come after the name.
- Suggestion: Write x++; instead.

## CL2006: ++ inside an expression

```
int x = 1;
int y = x++;
```

- Message: '++' cannot be used inside an expression.
- Suggestion: Put it on its own line.

## CL2006: Empty array list

```
int[] a = { };
```

- Message: An array needs at least one element.
- Suggestion: For example: int[] a = { 1, 2 };

## CL2007: A value on its own

```
int x = 1;
x;
```

- Message: This line does not change or print anything.
- Suggestion: Assign the result to a variable, or print it.

## CL2008: Reserved word as a name

```
int if = 1;
```

- Message: 'if' is a reserved word and cannot be used as a name.
- Suggestion: Choose a different name.

## CL2009: Number too large for int

```
print(3000000000);
```

- Message: 3000000000 is too large for an int (the largest is 2147483647).
- Suggestion: Use a smaller number or a double.

## CL2010: Nested too deeply

```
print(((((((((((((((((((((((((((((((((((((((((((((((((((((((((((((((((((((((1)))))))))))))))))))))))))))))))))))))))))))))))))))))))))))))))))))))));
```

- Message: This is nested more than 64 levels deep.
- Suggestion: Split it into smaller statements.

## CL3001: Misspelled name

```
int total = 0;
totl += 1;
```

- Message: 'totl' is not declared.
- Suggestion: Did you mean 'total'?

## CL3001: Used after its block

```
if (true) {
    int y = 1;
}
print(y);
```

- Message: 'y' is not declared.
- Suggestion: 'y' was declared inside a block that has ended. Declare it before that block.

## CL3001: Capital True

```
bool b = True;
```

- Message: 'True' is not declared.
- Suggestion: Write true in small letters.

## CL3001: Never declared

```
print(hello);
```

- Message: 'hello' is not declared.
- Suggestion: Declare it before using it.

## CL3002: Declared twice

```
int x = 1;
int x = 2;
```

- Message: 'x' is already declared.
- Suggestion: Choose another name, or assign without writing the type.

## CL3003: Quoted number

```
int x = "5";
```

- Message: A string cannot be stored in an int.
- Suggestion: Remove the quotes to write a number, or read one with readInt().

## CL3003: Number into text

```
string s = 5;
```

- Message: An int cannot be stored in a string.
- Suggestion: To turn a value into text, join it to text: "" + value

## CL3003: Decimal into int

```
int x = 2.5;
```

- Message: A double cannot be stored in an int.
- Suggestion: Use a double variable; CodeLens has no casts.

## CL3003: Number into bool

```
bool b = 1;
```

- Message: An int cannot be stored in a bool.
- Suggestion: A bool holds true, false or a comparison such as x > 0.

## CL3003: bool into int

```
int x = true;
```

- Message: A bool cannot be stored in an int.
- Suggestion: Use a bool variable to hold true or false.

## CL3003: List into a single value

```
int x = { 1 };
```

- Message: 'x' is a single int, not an array.
- Suggestion: Write int[] to declare an array.

## CL3004: && with numbers

```
bool b = 1 && 2;
```

- Message: '&&' cannot combine an int and an int.
- Suggestion: Both sides must be true or false, for example: x > 0 && y > 0

## CL3004: Ordering text

```
bool b = "a" < "b";
```

- Message: '<' cannot combine a string and a string.
- Suggestion: Only numbers can be put in order.

## CL3004: Comparing different types

```
bool b = 1 == "1";
```

- Message: '==' cannot combine an int and a string.
- Suggestion: Compare two values of the same type.

## CL3004: Arithmetic on bool

```
int x = true * 2;
```

- Message: '*' cannot combine a bool and an int.
- Suggestion: Arithmetic needs two numbers. Only + joins text.

## CL3004: Minus on bool

```
print(-true);
```

- Message: '-' cannot be used with a bool.
- Suggestion: Only numbers can be negated.

## CL3004: ! on a number

```
print(!1);
```

- Message: '!' cannot be used with an int.
- Suggestion: ! needs true or false, for example !(x > 0).

## CL3004: ++ on bool

```
bool b = true;
b++;
```

- Message: '++' needs a number, but this is a bool.
- Suggestion: Only an int or double variable can be counted up or down.

## CL3005: Number as a condition

```
int x = 1;
if (x) { }
```

- Message: A condition must be true or false, but this is an int.
- Suggestion: Compare it, for example: x > 0

## CL3005: Text as a condition

```
string s = "a";
if (s) { }
```

- Message: A condition must be true or false, but this is a string.
- Suggestion: Compare it, for example: s == "yes"

## CL3006: break outside a loop

```
break;
```

- Message: 'break' can only be used inside a loop.
- Suggestion: Put it inside the braces of a for or while loop.

## CL3007: Printing a whole array

```
int[] a = { 1 };
print(a);
```

- Message: The array 'a' cannot be used as a single value.
- Suggestion: Use a[0] or a.Length.

## CL3007: Array not created

```
int[] a;
```

- Message: An array must be created where it is declared.
- Suggestion: For example: int[] a = new int[5];

## CL3008: Index on a single value

```
int x = 1;
print(x[0]);
```

- Message: 'x' is an int, not an array, so it has no elements.
- Suggestion: Remove the brackets, or declare it as an array.

## CL3008: Length of text

```
string s = "a";
print(s.Length);
```

- Message: Only arrays have .Length, and 's' is a string.
- Suggestion: Text has no length in CodeLens.

## CL4001: Value never given

```
int x;
print(x);
```

- Message: 'x' has no value yet.
- Suggestion: Assign a value before reading it.

## CL4002: Division by zero

```
print(1 / 0);
```

- Message: Cannot divide by zero.
- Suggestion: Check that the divisor is not zero before dividing.

## CL4003: int overflow

```
int x = 2147483647;
x++;
```

- Message: The result 2147483648 does not fit in an int.
- Suggestion: An int goes from -2147483648 to 2147483647. Use a double for larger numbers.

## CL4003: double overflow

```
double d = 1.0;
while (true) {
    d *= 1000000000000.0;
}
```

- Message: The result is too large for a double.
- Suggestion: Check whether a loop keeps multiplying the same value.

## CL4004: Index outside the array

```
int[] a = { 1, 2 };
print(a[2]);
```

- Message: Index 2 is outside the array 'a' of length 2.
- Suggestion: Valid indexes are 0 to 1.

## CL4004: Index outside a one-element array

```
int[] a = { 1 };
print(a[1]);
```

- Message: Index 1 is outside the array 'a' of length 1.
- Suggestion: The only valid index is 0.

## CL4005: Text grows too long

```
string s = "0123456789";
while (true) {
    s += s;
}
```

- Message: This text would be longer than 1,000 characters.
- Suggestion: Check whether a loop keeps adding to the same text.

## CL4006: Endless loop

```
while (true) { }
```

- Message: The program was stopped after 5,000 steps.
- Suggestion: It may be repeating forever. Check that every loop can end.

## CL4007: Too much output

```
string s = "0123456789";
for (int i = 0; i < 6; i++) {
    s += s;
}
while (true) {
    print(s);
}
```

- Message: The program printed more than 10,000 characters.
- Suggestion: Check whether a loop prints more often than you meant.

## CL4008: Array of no elements

```
int[] a = new int[0];
```

- Message: An array cannot have 0 elements.
- Suggestion: An array has from 1 to 100 elements.

## CL4009: Input of the wrong kind

```
int n = readInt();
```

Typed: `ten`

- Message: "ten" is not a whole number.
- Suggestion: Type a whole number such as 42 or -7.

## CL4010: Too much text stored

```
string s = "0123456789";
for (int i = 0; i < 6; i++) {
    s += s;
}
while (true) {
    string copy = s;
}
```

- Message: The program stored more than 1,000,000 characters of text during this run.
- Suggestion: Every step is remembered so that Previous can return to it. Store long text fewer times.
