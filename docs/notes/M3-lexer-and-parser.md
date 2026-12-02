# Study notes: lexer and parser (Milestone 3)

## What they do

The **lexer** turns characters into tokens. The **parser** turns tokens into a tree that shows
the structure of the program. Neither one runs anything or checks types.

## Trace: `total = a + 2 * 3;`

Tokens:

| Kind | Text | Column |
|---|---|---|
| Identifier | total | 1 |
| Equals | = | 7 |
| Identifier | a | 9 |
| Plus | + | 11 |
| IntLiteral | 2 | 13 |
| Star | * | 15 |
| IntLiteral | 3 | 17 |
| Semicolon | ; | 18 |
| EndOfFile | | 19 |

Parser calls for the right-hand side:

```
ParseExpression → Or → And → Equality → Comparison → Additive
  Additive: Term → Unary → Primary            gives a
  Additive sees +, calls Term
      Term: Unary → Primary                   gives 2
      Term sees *, calls Unary → Primary      gives 3
      Term returns (2 * 3)
  Additive returns a + (2 * 3)
```

Tree:

```
AssignmentStatement (=)
├─ AssignmentTarget total
└─ BinaryExpression Add
   ├─ NameExpression a
   └─ BinaryExpression Multiply
      ├─ IntLiteralExpression 2
      └─ IntLiteralExpression 3
```

`*` binds tighter than `+` because `Term` is called from inside `Additive`.

## Important types

| Type | Purpose |
|---|---|
| `Lexer` | One pass over the text |
| `Token`, `TokenKind` | A classified piece of text with its position |
| `Parser` (three partial files) | Core and recovery, statements, expressions |
| `SyntaxNode` and subtypes | Immutable records forming the tree |
| `ValueSource` / `Expression` | Input and array creation are not expressions, so they cannot be nested |
| `DiagnosticBag` | Keeps at most 20 errors |

## Data structures and algorithms

- Tokens in a list; keywords in a dictionary (O(1) lookup).
- **Recursive descent:** one method per grammar rule. Left-associative operators use a loop,
  so `10 - 4 - 3` becomes `(10 - 4) - 3`.
- **Error recovery:** on a mistake the parser unwinds to the statement level and skips to `;`,
  past a block, to a closing `}` or to a new line that looks like a statement.
- **Complexity:** both stages are O(n) in the length of the source. The tree uses O(n) memory.

## Safety

- Source length is checked before anything else.
- Block nesting, `else if` chains, expression recursion and expression tree height are each
  limited to 64. Without this, `((((((…` could overflow the C# call stack and crash the app.
- Tests feed every prefix of a program and 3,000 random token mixtures to the parser.

## Trade-offs

- Hand-written parser instead of a generator such as ANTLR: no dependency, readable, and better
  control of beginner error messages; more code to maintain.
- The parser uses an exception internally to unwind. It never reaches callers; they receive
  diagnostics as data.

## Limitations

- These are accepted by the parser and must be rejected in Milestone 4: undeclared names,
  type mismatches, `break` outside a loop, `int x = { 1, 2 };`.
- Recovery is a heuristic. An unclosed comment or brace can produce a second, follow-on message.

## Likely questions

**Why separate the lexer from the parser?** The parser can then reason about words and symbols
instead of characters, comments and spaces.

**Why is `readInt() + 1` an error?** Input is not an `Expression`, so every expression finishes
in one step and the program only pauses between steps.

**How do you read -2147483648?** The positive number does not fit in an `int`, so the parser
reads the minus sign and that literal together.
