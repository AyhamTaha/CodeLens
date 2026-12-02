namespace CodeLens.Core.Diagnostics;

/// <summary>Stable identifiers. CL1xxx come from the lexer, CL2xxx from the parser.</summary>
public static class DiagnosticCodes
{
    public const string UnexpectedCharacter = "CL1001";
    public const string UnterminatedString = "CL1002";
    public const string UnknownEscape = "CL1003";
    public const string UnterminatedComment = "CL1004";
    public const string InvalidNumber = "CL1005";
    public const string NameTooLong = "CL1006";
    public const string CharacterLiteral = "CL1007";
    public const string SourceTooLong = "CL1008";
    public const string StringTooLong = "CL1009";

    public const string ExpectedToken = "CL2001";
    public const string ExpectedExpression = "CL2002";
    public const string UnexpectedToken = "CL2003";
    public const string BracesRequired = "CL2004";
    public const string MisplacedInput = "CL2005";
    public const string NotSupported = "CL2006";
    public const string NotAStatement = "CL2007";
    public const string ReservedName = "CL2008";
    public const string NumberOutOfRange = "CL2009";
    public const string NestingTooDeep = "CL2010";
}
