namespace CodeLens.Core.Syntax;

public enum MathMethod
{
    Abs,
    Max,
    Min,
    Pow,
    Sqrt,
    Round
}

public enum StringMethod
{
    Length,
    CharAt,
    Equals,
    EqualsIgnoreCase,
    Substring,
    IndexOf,
    ToUpperCase,
    ToLowerCase
}

public enum UnaryOperator
{
    Negate,
    Not
}

public enum BinaryOperator
{
    Or,
    And,
    Equal,
    NotEqual,
    Less,
    LessOrEqual,
    Greater,
    GreaterOrEqual,
    Add,
    Subtract,
    Multiply,
    Divide,
    Remainder
}

public enum AssignmentOperator
{
    Assign,
    Add,
    Subtract,
    Multiply,
    Divide,
    Remainder
}
