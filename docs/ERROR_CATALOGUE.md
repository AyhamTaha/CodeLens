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
System.out.println("a);
```

- Message: This text is missing its closing quote.
- Suggestion: Add " before the end of the line.

## CL1003: Unknown escape

```
System.out.println("a\q");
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
System.out.println(99999999999999999999);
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
System.out.println('a');
```

- Message: Single characters (char) are not supported yet.
- Suggestion: Use double quotes to write text.

## CL1008: Program too long

```
//xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx ... (10002 characters)
```

- Message: The program is longer than 10,000 characters.
- Suggestion: Shorten the program.

## CL1009: Text literal too long

```
System.out.println("xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx ... (1024 characters)
```

- Message: Text can be at most 1,000 characters long.
- Suggestion: Use shorter text.

## CL2011: No class around the code

```
class Main { }
```

- Message: A Java program needs a class with a main method.
- Suggestion: Start with: public class Main { public static void main(String[] args) { ... } }

## CL2001: Missing semicolon

```
int x = 5
System.out.println(x);
```

- Message: Expected ';' here.
- Suggestion: End the statement with ;.

## CL2001: Condition without parentheses

```
int x = 5;
if x > 0 { }
```

- Message: Expected '(' here.
- Suggestion: Put it in parentheses, for example: if (x > 0).

## CL2001: The word and

```
boolean a = true;
if (a and a) { }
```

- Message: Expected ')' here.
- Suggestion: Write && for 'and'.

## CL2001: The word or

```
boolean a = true;
if (a or a) { }
```

- Message: Expected ')' here.
- Suggestion: Write || for 'or'.

## CL2001: The word not

```
boolean a = true;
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
System.out.println(1);
```

- Message: Expected '}' here.
- Suggestion: The class needs a closing }.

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
System.out.println(1 + );
```

- Message: Expected a value here.
- Suggestion: Write a number, some text, true, false or a variable name.

## CL2011: A } too many

```
}
```

- Message: Nothing can follow the end of the class.
- Suggestion: Check for a } too many, which would end main early.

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
    System.out.println(1);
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
int s = input.nextInt() + 1;
```

- Message: Input must be the whole right-hand side of '='.
- Suggestion: Read into a variable first, for example: int n = input.nextInt();

## CL2006: var

```
var x = 1;
```

- Message: 'var' is not supported in CodeLens.
- Suggestion: Declare variables with int, double, boolean or String.

## CL2006: Small-letter string

```
string s = "a";
```

- Message: 'string' is not a type in CodeLens.
- Suggestion: Write String.

## CL2006: bool

```
bool b = true;
```

- Message: 'bool' is not a type in CodeLens.
- Suggestion: Write boolean.

## CL2006: float

```
float f = 1.5;
```

- Message: 'float' is not supported in CodeLens.
- Suggestion: Use double for numbers with decimals.

## CL1001: For-each loop

```
int[] a = { 1 };
for (int x : a) { }
```

- Message: ':' cannot be used here.
- Suggestion: A for-each loop is not supported yet. Count with an index: for (int i = 0; i < a.length; i++).

## CL2006: Defining a function

```
def f()
```

- Message: 'def' is not supported in CodeLens.
- Suggestion: Your own methods come in a later stage. Write the statements in main.

## CL2006: Capital If

```
If (true) { }
```

- Message: Calling 'If' is not supported.
- Suggestion: Did you mean if? Capital letters matter.

## CL2006: println

```
println(1);
```

- Message: Calling 'println' is not supported.
- Suggestion: Write System.out.println(value); in full.

## CL2006: Reading without a Scanner

```
int n = nextInt();
```

- Message: Calling 'nextInt' is not supported.
- Suggestion: Read through a Scanner, for example: int n = input.nextInt();

## CL2006: elif

```
int x = 0;
if (x > 0) { } elif (x < 0) { }
```

- Message: 'elif' is not a Java word.
- Suggestion: Write else if, with a space.

## CL2006: Calling an unknown function

```
sqrt(4);
```

- Message: Calling 'sqrt' is not supported.
- Suggestion: Your own methods come in a later stage. Write the statements in main.

## CL2006: Console.WriteLine

```
Console.WriteLine(1);
```

- Message: 'Console' is C#, not Java.
- Suggestion: Use System.out.println(value); to write.

## CL2006: printf

```
System.out.printf("%d", 1);
```

- Message: 'System.out.printf' is not supported.
- Suggestion: To write, use System.out.println(value); or System.out.print(value);

## CL2006: Length with parentheses

```
int[] a = { 1 };
System.out.println(a.length());
```

- Message: The length of an array is not a method.
- Suggestion: Write a.length without parentheses.

## CL2006: ToString

```
int x = 1;
System.out.println(x.ToString());
```

- Message: Only '.length' of an array is supported after a name.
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

- Message: Casts are not supported yet.
- Suggestion: Casts come in a later stage. An int can be stored in a double directly.

## CL2006: Block on its own

```
{ System.out.println(1); }
```

- Message: A block on its own is not supported.
- Suggestion: Blocks belong to if, else, while, do or for.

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

- Message: Put the brackets after the type.
- Suggestion: For example: int[] a = new int[5];

## CL2006: ++ inside an expression

```
int x = 1;
int y = x++;
```

- Message: '++' cannot be used inside an expression.
- Suggestion: Put it on its own line.

## CL2006: new together with a list

```
int[] a = new int[] { 1 };
```

- Message: Give the length inside the brackets.
- Suggestion: To list the elements, write only { ... }, for example: int[] a = { 1, 2 };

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
System.out.println(3000000000);
```

- Message: 3000000000 is too large for an int (the largest is 2147483647).
- Suggestion: Use a smaller number or a double.

## CL2010: Nested too deeply

```
System.out.println(((((((((((((((((((((((((((((((((((((((((( ... (162 characters)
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
System.out.println(y);
```

- Message: 'y' is not declared.
- Suggestion: 'y' was declared inside a block that has ended. Declare it before that block.

## CL3001: Capital True

```
boolean b = True;
```

- Message: 'True' is not declared.
- Suggestion: Write true in small letters.

## CL3001: Never declared

```
System.out.println(hello);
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

- Message: A String cannot be stored in an int.
- Suggestion: Remove the quotes to write a number, or read one with nextInt().

## CL3003: Number into text

```
String s = 5;
```

- Message: An int cannot be stored in a String.
- Suggestion: To turn a value into text, join it to text: "" + value

## CL3003: Decimal into int

```
int x = 2.5;
```

- Message: A double cannot be stored in an int.
- Suggestion: Java will not drop the fraction by itself. Use a double variable.

## CL3003: Number into boolean

```
boolean b = 1;
```

- Message: An int cannot be stored in a boolean.
- Suggestion: A boolean holds true, false or a comparison such as x > 0.

## CL3003: boolean into int

```
int x = true;
```

- Message: A boolean cannot be stored in an int.
- Suggestion: Use a boolean variable to hold true or false.

## CL3003: List into a single value

```
int x = { 1 };
```

- Message: 'x' is a single int, not an array.
- Suggestion: Write int[] to declare an array.

## CL3004: && with numbers

```
boolean b = 1 && 2;
```

- Message: '&&' cannot combine an int and an int.
- Suggestion: Both sides must be true or false, for example: x > 0 && y > 0

## CL3004: Ordering text

```
boolean b = "a" < "b";
```

- Message: '<' cannot combine a String and a String.
- Suggestion: Only numbers can be put in order.

## CL3004: Comparing different types

```
boolean b = 1 == "1";
```

- Message: '==' cannot combine an int and a String.
- Suggestion: Compare two values of the same type.

## CL3004: Arithmetic on boolean

```
int x = true * 2;
```

- Message: '*' cannot combine a boolean and an int.
- Suggestion: Arithmetic needs two numbers. Only + joins text.

## CL3004: Minus on boolean

```
System.out.println(-true);
```

- Message: '-' cannot be used with a boolean.
- Suggestion: Only numbers can be negated.

## CL3004: ! on a number

```
System.out.println(!1);
```

- Message: '!' cannot be used with an int.
- Suggestion: ! needs true or false, for example !(x > 0).

## CL3004: ++ on boolean

```
boolean b = true;
b++;
```

- Message: '++' needs a number, but this is a boolean.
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
String s = "a";
if (s) { }
```

- Message: A condition must be true or false, but this is a String.
- Suggestion: A condition must be true or false. Comparing text comes in a later stage.

## CL3006: break outside a loop

```
break;
```

- Message: 'break' can only be used inside a loop.
- Suggestion: Put it inside the braces of a for, while or do loop.

## CL3007: Printing a whole array

```
int[] a = { 1 };
System.out.println(a);
```

- Message: The array 'a' cannot be used as a single value.
- Suggestion: Use a[0] or a.length.

## CL3007: Array not created

```
int[] a;
```

- Message: An array must be created where it is declared.
- Suggestion: For example: int[] a = new int[5];

## CL3008: Index on a single value

```
int x = 1;
System.out.println(x[0]);
```

- Message: 'x' is an int, not an array, so it has no elements.
- Suggestion: Remove the brackets, or declare it as an array.

## CL3008: Length of text

```
String s = "a";
System.out.println(s.length);
```

- Message: Only arrays have .length, and 's' is a String.
- Suggestion: In Java text uses length(), which comes in a later stage.

## CL3009: Changing a final variable

```
final int max = 10;
max = 11;
```

- Message: 'max' is final, so it cannot be changed.
- Suggestion: Remove final if the value has to change.

## CL3010: Value never given

```
int x;
System.out.println(x);
```

- Message: 'x' might not have been initialized.
- Suggestion: Give it a value on every path before this line, for example where it is declared.

## CL3011: Code after an endless loop

```
while (true) { }
System.out.println(1);
```

- Message: This statement can never be reached.
- Suggestion: Check the loop, break or continue above it.

## CL3012: Scanner without the import

```
public class Main { public static void main(String[] args) { Scanner in = new Scanner(System.in); } }
```

- Message: Scanner has not been imported.
- Suggestion: Add this line above the class: import java.util.Scanner;

## CL4002: Division by zero

```
int zero = 0;
System.out.println(1 / zero);
```

- Message: ArithmeticException: an int cannot be divided by zero.
- Suggestion: Check that the divisor is not zero before dividing.

## CL4004: Index outside the array

```
int[] a = { 1, 2 };
System.out.println(a[2]);
```

- Message: ArrayIndexOutOfBoundsException: Index 2 is outside the array 'a' of length 2.
- Suggestion: Valid indexes are 0 to 1.

## CL4004: Index outside a one-element array

```
int[] a = { 1 };
System.out.println(a[1]);
```

- Message: ArrayIndexOutOfBoundsException: Index 1 is outside the array 'a' of length 1.
- Suggestion: The only valid index is 0.

## CL4005: Text grows too long

```
String s = "0123456789";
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
String s = "0123456789";
for (int i = 0; i < 6; i++) {
    s += s;
}
while (true) {
    System.out.println(s);
}
```

- Message: The program printed more than 10,000 characters.
- Suggestion: Check whether a loop prints more often than you meant.

## CL4008: Array with a negative length

```
int n = -1;
int[] a = new int[n];
```

- Message: NegativeArraySizeException: an array cannot have -1 elements.
- Suggestion: Use a length from 0 to 100.

## CL4009: Input of the wrong kind

```
int n = input.nextInt();
```

Typed: `ten`

- Message: InputMismatchException: "ten" is not a whole number that fits in an int.
- Suggestion: In Java the program stops here. Press Reset to run it again with another value.

## CL4010: Too much text stored

```
String s = "0123456789";
for (int i = 0; i < 6; i++) {
    s += s;
}
while (true) {
    String copy = s;
}
```

- Message: The program stored more than 1,000,000 characters of text during this run.
- Suggestion: Every step is remembered so that Previous can return to it. Store long text fewer times.

## CL4011: Empty line for a number

```
int n = input.nextInt();
```

Typed: ``

- Message: The line is empty, so Java keeps waiting.
- Suggestion: Type a value, then send it.
