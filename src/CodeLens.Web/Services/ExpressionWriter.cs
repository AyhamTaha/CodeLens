using System.Text;
using CodeLens.Core.Execution;
using CodeLens.Core.Semantics;
using CodeLens.Core.Syntax;

namespace CodeLens.Web.Services;

/// <summary>
/// Writes an expression tree back as Java, with the parts already worked out replaced by their
/// values. Parentheses are added only where the tree needs them.
/// </summary>
public sealed class ExpressionWriter
{
    private const int MaxQuotedLength = 40;

    // How tightly each kind of expression holds together, from loosest to tightest.
    private const int Loosest = 1;
    private const int Prefix = 8;
    private const int Primary = 9;

    private readonly IReadOnlyDictionary<Expression, Value> _known;
    private readonly StringBuilder _text = new();

    private ExpressionWriter(IReadOnlyDictionary<Expression, Value> known) => _known = known;

    /// <param name="known">The parts to show as values, looked up by node identity.</param>
    public static string Write(Expression expression, IReadOnlyDictionary<Expression, Value> known)
    {
        var writer = new ExpressionWriter(known);
        writer.Append(expression, Loosest, wrapNegative: false);
        return writer._text.ToString();
    }

    public static string TextOf(Value value) => ValueFormatter.Format(value, MaxQuotedLength);

    public static string SymbolOf(BinaryOperator op) => op switch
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
        BinaryOperator.Remainder => "%",
        _ => throw new InvalidOperationException($"{op} has no symbol.")
    };

    private static int StrengthOf(Expression expression) => expression switch
    {
        ConditionalExpression => Loosest,
        BinaryExpression binary => binary.Operator switch
        {
            BinaryOperator.Or => 2,
            BinaryOperator.And => 3,
            BinaryOperator.Equal or BinaryOperator.NotEqual => 4,
            BinaryOperator.Add or BinaryOperator.Subtract => 6,
            BinaryOperator.Multiply or BinaryOperator.Divide or BinaryOperator.Remainder => 7,
            _ => 5
        },
        UnaryExpression or CastExpression => Prefix,
        _ => Primary
    };

    /// <param name="needed">The least strength that may stand here without parentheses.</param>
    /// <param name="wrapNegative">True where a negative value would read badly without them.</param>
    private void Append(Expression expression, int needed, bool wrapNegative)
    {
        if (_known.TryGetValue(expression, out var value))
        {
            var shown = TextOf(value);
            Enclose(wrapNegative && shown.StartsWith('-'), () => _text.Append(shown));
            return;
        }

        Enclose(StrengthOf(expression) < needed, () => AppendNode(expression));
    }

    private void Enclose(bool parentheses, Action write)
    {
        if (parentheses)
        {
            _text.Append('(');
        }

        write();

        if (parentheses)
        {
            _text.Append(')');
        }
    }

    private void AppendNode(Expression expression)
    {
        switch (expression)
        {
            case IntLiteralExpression literal:
                _text.Append(TextOf(new IntValue(literal.Value)));
                break;
            case DoubleLiteralExpression literal:
                _text.Append(TextOf(new DoubleValue(literal.Value)));
                break;
            case BoolLiteralExpression literal:
                _text.Append(TextOf(new BoolValue(literal.Value)));
                break;
            case StringLiteralExpression literal:
                _text.Append(TextOf(new StringValue(literal.Value)));
                break;
            case CharLiteralExpression literal:
                _text.Append(TextOf(new CharValue(literal.Value)));
                break;
            case NameExpression name:
                _text.Append(name.Name);
                break;
            case LengthExpression length:
                _text.Append(length.ArrayName).Append(".length");
                break;
            case IndexExpression element:
                _text.Append(element.ArrayName).Append('[');
                Append(element.Index, Loosest, wrapNegative: false);
                _text.Append(']');
                break;
            case RowElementExpression element:
                AppendRow(element.Row);
                _text.Append('[');
                Append(element.Index, Loosest, wrapNegative: false);
                _text.Append(']');
                break;
            case RowLengthExpression length:
                AppendRow(length.Row);
                _text.Append(".length");
                break;
            case UnaryExpression unary:
                _text.Append(unary.Operator == UnaryOperator.Not ? '!' : '-');
                // "--a" would be a different operator, so a second sign is always enclosed.
                var doubled = unary is { Operator: UnaryOperator.Negate, Operand: UnaryExpression };
                Append(unary.Operand, doubled ? Primary : Prefix, wrapNegative: true);
                break;
            case CastExpression cast:
                _text.Append('(').Append(new TypeSymbol(cast.Target)).Append(") ");
                Append(cast.Operand, Prefix, wrapNegative: true);
                break;
            case BinaryExpression binary:
                var strength = StrengthOf(binary);
                Append(binary.Left, strength, wrapNegative: false);
                _text.Append(' ').Append(SymbolOf(binary.Operator)).Append(' ');
                Append(binary.Right, strength + 1, wrapNegative: true);
                break;
            case ConditionalExpression choice:
                Append(choice.Condition, Loosest + 1, wrapNegative: false);
                _text.Append(" ? ");
                Append(choice.WhenTrue, Loosest + 1, wrapNegative: false);
                _text.Append(" : ");
                Append(choice.WhenFalse, Loosest, wrapNegative: false);
                break;
            case CallExpression call:
                _text.Append(call.Name);
                AppendArguments(call.Arguments);
                break;
            case MathCallExpression call:
                _text.Append("Math.").Append(Camel(call.Method.ToString()));
                AppendArguments(call.Arguments);
                break;
            case StringCallExpression call:
                Append(call.Target, Primary, wrapNegative: true);
                _text.Append('.').Append(Camel(call.Method.ToString()));
                AppendArguments(call.Arguments);
                break;
            default:
                throw new InvalidOperationException($"Unknown expression {expression.GetType().Name}.");
        }
    }

    /// <summary>
    /// The row in a[i][j] keeps its name even once it is known: "array #2[0]" would say less.
    /// </summary>
    private void AppendRow(IndexExpression row)
    {
        _text.Append(row.ArrayName).Append('[');
        Append(row.Index, Loosest, wrapNegative: false);
        _text.Append(']');
    }

    private void AppendArguments(IReadOnlyList<Expression> arguments)
    {
        _text.Append('(');
        for (var i = 0; i < arguments.Count; i++)
        {
            _text.Append(i == 0 ? string.Empty : ", ");
            Append(arguments[i], Loosest, wrapNegative: false);
        }

        _text.Append(')');
    }

    private static string Camel(string name) => char.ToLowerInvariant(name[0]) + name[1..];
}
