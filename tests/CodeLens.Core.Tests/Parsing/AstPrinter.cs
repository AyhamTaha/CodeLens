using System.Globalization;
using CodeLens.Core.Semantics;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Tests.Parsing;

/// <summary>Writes a syntax tree as compact text, so tests can compare whole trees.</summary>
internal static class AstPrinter
{
    public static string Print(ProgramSyntax program) =>
        string.Join('\n', program.Statements.Select(Statement));

    private static string Statement(Statement statement) => statement switch
    {
        DeclarationStatement s => s.Initializer is null
            ? $"(decl {Type(s.Type)} {s.Name})"
            : $"(decl {Type(s.Type)} {s.Name} {Value(s.Initializer)})",
        AssignmentStatement s => $"({Assignment(s.Operator)} {Target(s.Target)} {Value(s.Value)})",
        IncrementStatement s => $"({(s.IsDecrement ? "--" : "++")} {Target(s.Target)})",
        OutputStatement s => $"({(s.AppendsNewLine ? "print" : "write")} {(s.Value is null ? "_" : Value(s.Value))})",
        ScannerStatement s => $"(scanner {s.Name})",
        DoWhileStatement s => $"(do {Statement(s.Body)} {Value(s.Condition)})",
        IfStatement s => s.Else is null
            ? $"(if {Value(s.Condition)} {Statement(s.Then)})"
            : $"(if {Value(s.Condition)} {Statement(s.Then)} {Statement(s.Else)})",
        WhileStatement s => $"(while {Value(s.Condition)} {Statement(s.Body)})",
        ForStatement s => $"(for {Optional(s.Initializer)} {(s.Condition is null ? "_" : Value(s.Condition))} " +
                          $"{Optional(s.Update)} {Statement(s.Body)})",
        BreakStatement => "(break)",
        ContinueStatement => "(continue)",
        BlockStatement s => "{" + string.Join(' ', s.Statements.Select(Statement)) + "}",
        _ => throw new InvalidOperationException(statement.GetType().Name)
    };

    private static string Optional(Statement? statement) => statement is null ? "_" : Statement(statement);

    private static string Type(TypeSyntax type) => new TypeSymbol(type.Element, type.IsArray).ToString();

    private static string Target(AssignmentTarget target) =>
        target.Index is null ? target.Name : $"(index {target.Name} {Value(target.Index)})";

    private static string Value(ValueSource value) => value switch
    {
        IntLiteralExpression e => e.Value.ToString(CultureInfo.InvariantCulture),
        DoubleLiteralExpression e => e.Value.ToString(CultureInfo.InvariantCulture) + "d",
        BoolLiteralExpression e => e.Value ? "true" : "false",
        StringLiteralExpression e => $"\"{e.Value}\"",
        NameExpression e => e.Name,
        UnaryExpression e => $"({(e.Operator == UnaryOperator.Negate ? "neg" : "not")} {Value(e.Operand)})",
        BinaryExpression e => $"({Binary(e.Operator)} {Value(e.Left)} {Value(e.Right)})",
        IndexExpression e => $"(index {e.ArrayName} {Value(e.Index)})",
        LengthExpression e => $"(length {e.ArrayName})",
        InputSource s => "(read " + s.Method switch
        {
            ScannerMethod.NextInt => "int",
            ScannerMethod.NextDouble => "double",
            ScannerMethod.NextBoolean => "boolean",
            ScannerMethod.Next => "word",
            _ => "String"
        } + ")",
        NewArraySource s => $"(new {new TypeSymbol(s.ElementType)} {Value(s.Length)})",
        ArrayListSource s => "(list " + string.Join(' ', s.Elements.Select(Value)) + ")",
        _ => throw new InvalidOperationException(value.GetType().Name)
    };

    private static string Assignment(AssignmentOperator op) => op switch
    {
        AssignmentOperator.Assign => "=",
        AssignmentOperator.Add => "+=",
        AssignmentOperator.Subtract => "-=",
        AssignmentOperator.Multiply => "*=",
        AssignmentOperator.Divide => "/=",
        _ => "%="
    };

    private static string Binary(BinaryOperator op) => op switch
    {
        BinaryOperator.Or => "||",
        BinaryOperator.And => "&&",
        BinaryOperator.Equal => "==",
        BinaryOperator.NotEqual => "!=",
        BinaryOperator.Less => "<",
        BinaryOperator.LessOrEqual => "<=",
        BinaryOperator.Greater => ">",
        BinaryOperator.GreaterOrEqual => ">=",
        BinaryOperator.Add => "+",
        BinaryOperator.Subtract => "-",
        BinaryOperator.Multiply => "*",
        BinaryOperator.Divide => "/",
        _ => "%"
    };
}
