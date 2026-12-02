namespace CodeLens.Core.Lexing;

public enum TokenKind
{
    EndOfFile,

    /// <summary>Text the lexer rejected. A diagnostic has already been reported for it.</summary>
    Bad,

    Identifier,
    IntLiteral,
    DoubleLiteral,
    StringLiteral,

    IntKeyword,
    DoubleKeyword,
    BoolKeyword,
    StringKeyword,
    IfKeyword,
    ElseKeyword,
    ForKeyword,
    WhileKeyword,
    BreakKeyword,
    ContinueKeyword,
    TrueKeyword,
    FalseKeyword,
    NewKeyword,
    PrintKeyword,
    WriteKeyword,
    ReadIntKeyword,
    ReadDoubleKeyword,
    ReadBoolKeyword,
    ReadStringKeyword,

    LeftParen,
    RightParen,
    LeftBrace,
    RightBrace,
    LeftBracket,
    RightBracket,
    Semicolon,
    Comma,
    Dot,

    Equals,
    PlusEquals,
    MinusEquals,
    StarEquals,
    SlashEquals,
    PercentEquals,
    PlusPlus,
    MinusMinus,

    Plus,
    Minus,
    Star,
    Slash,
    Percent,
    Bang,
    EqualsEquals,
    BangEquals,
    Less,
    LessEquals,
    Greater,
    GreaterEquals,
    AmpersandAmpersand,
    PipePipe
}
