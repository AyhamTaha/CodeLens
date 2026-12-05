using CodeLens.Core.Execution;
using CodeLens.Core.Syntax;

namespace CodeLens.Core.Semantics;

/// <summary>
/// Java's constant expressions: values the compiler can already work out, made of literals,
/// operators and final variables that were given a constant.
/// </summary>
internal static class ConstantExpression
{
    private static readonly ExpressionEvaluator Evaluator = new(ExecutionLimits.Default);

    /// <returns>The value, or null if the expression is not a constant.</returns>
    public static Value? ValueOf(Expression expression, Func<string, Value?> constant, SemanticInfo info) =>
        IsConstant(expression, constant)
            ? Evaluator.Evaluate(expression, constant, conditionalTypes: info.ConditionalTypes,
                intern: info.Intern).Value
            : null;

    // The parser limits the depth of a tree, so this recursion is bounded.
    private static bool IsConstant(Expression expression, Func<string, Value?> constant) => expression switch
    {
        IntLiteralExpression or DoubleLiteralExpression or BoolLiteralExpression or StringLiteralExpression or
            CharLiteralExpression => true,
        CastExpression cast => IsConstant(cast.Operand, constant),
        ConditionalExpression choice => IsConstant(choice.Condition, constant) &&
            IsConstant(choice.WhenTrue, constant) && IsConstant(choice.WhenFalse, constant),
        NameExpression name => constant(name.Name) is not null,
        UnaryExpression unary => IsConstant(unary.Operand, constant),
        BinaryExpression binary => IsConstant(binary.Left, constant) && IsConstant(binary.Right, constant),
        _ => false
    };
}
