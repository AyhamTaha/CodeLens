namespace CodeLens.Core.Diagnostics;

/// <summary>Stable identifiers. CL1xxx lexer, CL2xxx parser, CL3xxx type checker, CL4xxx while running.</summary>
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
    public const string ProgramShape = "CL2011";

    public const string UndeclaredName = "CL3001";
    public const string AlreadyDeclared = "CL3002";
    public const string TypeMismatch = "CL3003";
    public const string InvalidOperands = "CL3004";
    public const string ConditionNotBool = "CL3005";
    public const string LoopControlOutsideLoop = "CL3006";
    public const string ArrayMisuse = "CL3007";
    public const string NotAnArray = "CL3008";
    public const string FinalAssigned = "CL3009";
    public const string NotInitialized = "CL3010";
    public const string Unreachable = "CL3011";
    public const string ScannerMisuse = "CL3012";
    public const string MethodMisuse = "CL3013";
    public const string SwitchSelector = "CL3014";
    public const string DuplicateCase = "CL3015";
    public const string CaseNotConstant = "CL3016";
    public const string MissingReturn = "CL3017";

    public const string DivisionByZero = "CL4002";
    public const string IndexOutOfRange = "CL4004";
    public const string TextTooLong = "CL4005";
    public const string StepLimitReached = "CL4006";
    public const string TooMuchOutput = "CL4007";
    public const string BadArrayLength = "CL4008";
    public const string InputMismatch = "CL4009";
    public const string TooMuchStoredText = "CL4010";
    public const string InputNotAccepted = "CL4011";
    public const string ScannerClosed = "CL4012";
    public const string NullText = "CL4013";
    public const string TextIndexOutOfRange = "CL4014";
    public const string StackOverflow = "CL4015";
}
