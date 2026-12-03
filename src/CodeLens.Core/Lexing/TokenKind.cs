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

    // Reserved words, from IntKeyword to ImportKeyword.
    IntKeyword,
    DoubleKeyword,
    BooleanKeyword,
    StringKeyword,
    IfKeyword,
    ElseKeyword,
    ForKeyword,
    WhileKeyword,
    DoKeyword,
    BreakKeyword,
    ContinueKeyword,
    TrueKeyword,
    FalseKeyword,
    NewKeyword,
    FinalKeyword,
    PublicKeyword,
    StaticKeyword,
    ClassKeyword,
    VoidKeyword,
    ImportKeyword,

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
