using System.Globalization;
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
        OutputStatement s => $"({(s.AppendsNewLine ? "print" : "write")} {Value(s.Value)})",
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

    private static string Type(TypeSyntax type) =>
        type.Element.ToString().ToLowerInvariant() + (type.IsArray ? "[]" : string.Empty);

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
        InputSource s => $"(read {s.Type.ToString().ToLowerInvariant()})",
        NewArraySource s => $"(new {s.ElementType.ToString().ToLowerInvariant()} {Value(s.Length)})",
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
