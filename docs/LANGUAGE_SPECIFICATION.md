# CodeLens Language Specification (draft v0.1)

> **Replaced by [JAVA_SPECIFICATION.md](JAVA_SPECIFICATION.md) on 2026-12-03.** This describes the
> earlier teaching language, kept for history. The limits in section 9 still apply.

> **Status: syntax is parsed (M3), and names and types are checked (M4). The engine runs declarations, assignments, output, `if`, loops, `break` and `continue` (M7), arrays (M8) and input (M9).** See [PROGRESS.md](PROGRESS.md) for what is implemented. This spec is the contract the lexer, parser and engine are tested against.

The CodeLens language is a **small educational language with C#-like syntax**. It is **not C#**.
Anything not listed here is rejected with a diagnostic.

## 1. Program structure

A program is a flat list of statements, executed top to bottom. No classes, namespaces,
`using` directives or user-defined functions.

## 2. Lexical rules

- Comments: `// line` and `/* block */` (no nesting).
- Identifiers: `[A-Za-z_][A-Za-z0-9_]*`, case-sensitive, ASCII only, max 64 characters.
- Keywords: `int double bool string if else for while break continue true false new`.
- Built-in names (reserved): `print write readInt readDouble readBool readString`.
- Integer literals: `0`, `42`. Double literals: `3.14` (digits on both sides of the dot).
- String literals: `"text"` with escapes `\n \t \" \\`. Strings cannot span lines.

## 3. Types

| Type | Values | Notes |
|---|---|---|
| `int` | -2147483648 … 2147483647 | Overflow is a runtime error (unlike default C#). |
| `double` | 64-bit floating point | |
| `bool` | `true`, `false` | |
| `string` | up to 1,000 characters | |
| `int[] double[] bool[] string[]` | one-dimensional, length 1–100 | |

Types are checked **before** execution. The only implicit conversion is `int` → `double`.
There are no casts in the MVP. `x += y` is allowed when `x + y` can be stored back in `x`
(so `text += 5` is valid and `count += 1.5` is not for an `int`). A `double` result too large
to represent is a runtime error.

## 4. Statements

```
int x;                      // declared, unassigned
int y = 10;
double avg = y / 4.0;
int[] a = new int[5];       // elements start at 0 / 0.0 / false / ""
int[] b = { 3, 1, 4 };

x = y + 1;
x += 2;   x -= 1;   x *= 3;   x /= 2;   x %= 5;
x++;      x--;              // statements only, not usable inside expressions
a[0] = 7; a[1] += a[0]; a[2]++;

print(x);                   // writes the value and a newline
write("x = ");              // writes without a newline

if (x > 0) { ... } else if (x < 0) { ... } else { ... }
while (x > 0) { ... }
for (int i = 0; i < a.Length; i++) { ... }
break;  continue;           // inside loops only
```

- Braces are **required** for every `if`, `else`, `while` and `for` body.
- `for` header: optional initializer (declaration or assignment), optional condition,
  optional update (assignment or `++`/`--`).

## 5. Input

```
int n = readInt();
name = readString();
a[i] = readInt();
```

`readInt`, `readDouble`, `readBool`, `readString` may appear **only as the entire right-hand side**
of a declaration or `=` assignment. `int s = readInt() + 1;` is an error. This keeps every
expression free of side effects, so each step is atomic and can pause cleanly for input.
Invalid input (for example `abc` for `readInt`) shows an error and asks again.

## 6. Expressions

From lowest to highest precedence:

| Operators | Operands | Result |
|---|---|---|
| `\|\|` | bool | bool (short-circuit) |
| `&&` | bool | bool (short-circuit) |
| `== !=` | same type, or int/double mix | bool |
| `< <= > >=` | numeric | bool |
| `+ -` | numeric; `+` also concatenates if either side is `string` | numeric / string |
| `* / %` | numeric | numeric |
| unary `- !` | numeric / bool | same |
| `a[i]`, `a.Length`, `( )`, literals, names | | |

- `int / int` truncates toward zero (`7 / 2` is `3`).
- Division or remainder by zero is a runtime error for **both** `int` and `double`
  (C# gives Infinity for doubles; CodeLens reports an error because it is clearer for beginners).
- `bool` converts to text as `true` / `false`; `double` uses invariant culture (`.` separator).

## 7. Scope rules

- Each `{ }` block creates a scope; `for` variables belong to the loop.
- A name cannot be redeclared while a variable with that name is visible (no shadowing).
- Reading an unassigned variable is a runtime error.

## 8. Arrays

- An array must be created in its declaration (`int[] a;` alone is an error).
- The array variable cannot be reassigned or copied after declaration (`b = a;` is an error).
  This avoids reference aliasing in the MVP.
- An array name is only used as `a[i]` or `a.Length`; it cannot be printed, compared or joined
  to text as a whole.
- Index must be an `int` in `0 … Length-1`, otherwise a runtime error naming the index and length.

## 9. Limits

| Limit | Value |
|---|---|
| Source length | 10,000 characters |
| Nesting depth, counted separately for blocks (including `else if` chains), nested expressions and operator chains (`1 + 1 + 1 ...`) | 64 |
| Executed steps per run | 5,000 |
| Array length | 100 |
| String length | 1,000 |
| Total output | 10,000 characters |
| Text stored in one run | 1,000,000 characters |

Stored text is counted each time a step puts a `string` into a variable or an array element, by
declaring, assigning, copying or reading input; an array literal counts all its elements. The
total only grows during a run. It exists because every step is kept for Previous. A step that
would pass the limit stores nothing and stops the run.

## 10. Not supported

Functions/methods, classes, objects, `char`, `decimal`, `var`, casts, ternary `?:`, `switch`,
`do`, `foreach`, multi-dimensional arrays, string indexing or methods, exceptions, `Console.WriteLine`,
file, network or process access.

## 11. Grammar (EBNF)

```
program     = { statement } ;
statement   = declaration ";" | simple ";" | output ";" | if | while | for
            | "break" ";" | "continue" ";" ;
block       = "{" { statement } "}" ;
declaration = type IDENT [ "=" initializer ] ;
type        = ( "int" | "double" | "bool" | "string" ) [ "[" "]" ] ;
initializer = expression | input | arrayNew | arrayList ;
arrayNew    = "new" ( "int" | "double" | "bool" | "string" ) "[" expression "]" ;
arrayList   = "{" expression { "," expression } "}" ;
simple      = target ( "=" ( expression | input )
                     | ( "+=" | "-=" | "*=" | "/=" | "%=" ) expression
                     | "++" | "--" ) ;
target      = IDENT [ "[" expression "]" ] ;
input       = ( "readInt" | "readDouble" | "readBool" | "readString" ) "(" ")" ;
output      = ( "print" | "write" ) "(" expression ")" ;
if          = "if" "(" expression ")" block [ "else" ( if | block ) ] ;
while       = "while" "(" expression ")" block ;
for         = "for" "(" [ declaration | simple ] ";" [ expression ] ";" [ simple ] ")" block ;
expression  = or ;
or          = and { "||" and } ;
and         = equality { "&&" equality } ;
equality    = comparison { ( "==" | "!=" ) comparison } ;
comparison  = additive { ( "<" | "<=" | ">" | ">=" ) additive } ;
additive    = term { ( "+" | "-" ) term } ;
term        = unary { ( "*" | "/" | "%" ) unary } ;
unary       = ( "-" | "!" ) unary | postfix ;
postfix     = primary | IDENT "[" expression "]" | IDENT "." "Length" ;
primary     = INT | DOUBLE | STRING | "true" | "false" | IDENT | "(" expression ")" ;
```
