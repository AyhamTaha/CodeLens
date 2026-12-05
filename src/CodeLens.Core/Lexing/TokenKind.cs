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

    /// <summary>One character in single quotes. The text of the token is that character.</summary>
    CharLiteral,

    // Reserved words, from IntKeyword to ImportKeyword.
    IntKeyword,
    CharKeyword,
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
    SwitchKeyword,
    CaseKeyword,
    DefaultKeyword,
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
    Question,
    Colon,
    Arrow,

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
