using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

using CohEngine.Core.Data;
using CohEngine.Core.Diagnostics;
using CohEngine.Core.Maths;

namespace CohEngine.Core.Expressions;

/// <summary>
/// <c>Expressions.Parse</c> for a magnitude: the keywords are substituted as text, in order, and the arithmetic
/// left is evaluated. Floats are rendered as .NET renders them, and constants are replaced before the functions.
/// </summary>
internal static partial class Evaluator
{
    private const double DoubleEpsilon = 5e-324;

    [GeneratedRegex(@"(?<name>[a-zA-Z\-_\.]+)>variableVal", RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
    private static partial Regex VariableVal { get; }

    [GeneratedRegex(@"powerGroupIn\((?<group>[a-zA-Z0-9_\-\.]+)\)", RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
    private static partial Regex PowerGroupIn { get; }

    [GeneratedRegex(@"powerGroupNotIn\((?<group>[a-zA-Z0-9_\-\.]+)\)", RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
    private static partial Regex PowerGroupNotIn { get; }

    [GeneratedRegex(@"\b(?<word>and|or)\s*\(", RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
    private static partial Regex AndOrCall { get; }

    /// <summary>
    /// Evaluates an effect's magnitude expression. Only the keywords and functions the committed builds use are
    /// substituted; anything else is refused rather than evaluated to the 0 Mids returns on a parse failure.
    /// </summary>
    /// <param name="effect">The effect whose <c>ExprMagnitude</c> is read.</param>
    /// <param name="power">The power that owns the effect once assembled.</param>
    /// <param name="context">The build state, or null.</param>
    /// <param name="scale">The <c>@StdResult</c> value.</param>
    /// <param name="modifier">The <c>modifier&gt;current</c> value.</param>
    /// <returns>The magnitude, single precision.</returns>
    /// <exception cref="NotSupportedException">E08 for an expression outside the ported keywords and grammar, or one that needs a context when none was given.</exception>
    public static double EvaluateMagnitude(Effect effect, Power power, ExpressionContext? context, double scale, double modifier)
    {
        ExpressionContext NeedContext(string what)
        {
            return context ?? throw Unported(effect, power, $"{what}, which needs the build context");
        }

        (string Keyword, Func<string> Text)[] constants =
        [
            ("power.base>activateperiod", () => FloatText(power.ActivatePeriod)),
            ("power.base>activatetime", () => FloatText(power.CastTime)),
            ("power.base>areafactor", () => FloatText(power.AoeModifier)),
            ("power.base>endcost", () => FloatText(power.EndCost)),
            ("power.base>rechargetime", () => FloatText(power.BaseRechargeTime)),
            ("@StdResult", () => FloatText(scale)),
            ("modifier>current", () => FloatText(modifier)),
            ("source>Max.kHitPoints", () => FloatText(NeedContext("source>Max.kHitPoints").PrevHpMax)),
            ("cfg>player>hp", () => (context?.PlayerHpPercent ?? ExpressionContext.DefaultPlayerHpPercent).ToString(CultureInfo.InvariantCulture)),
        ];
        string expr = effect.ExprMagnitude;
        foreach ((string keyword, Func<string> text) in constants)
        {
            if (expr.Contains(keyword, StringComparison.Ordinal))
            {
                expr = expr.Replace(keyword, text(), StringComparison.Ordinal);
            }
        }

        expr = VariableVal.Replace(expr, match =>
        {
            string name = match.Groups["name"].Value;
            if (string.Equals(name, power.FullName, StringComparison.Ordinal) && (context is null || !context.VariableValues.ContainsKey(name)))
            {
                return power.VariableValue.ToString(CultureInfo.InvariantCulture);
            }

            return NeedContext($"the variable value of another power ({name})").VariableValues.GetValueOrDefault(name, 0).ToString(CultureInfo.InvariantCulture);
        });
        expr = PowerGroupIn.Replace(expr, match => power.FullName.StartsWith(match.Groups["group"].Value, StringComparison.Ordinal) ? "1" : "0");
        expr = PowerGroupNotIn.Replace(expr, match => power.FullName.StartsWith(match.Groups["group"].Value, StringComparison.Ordinal) ? "0" : "1");
        expr = ReplaceOwnerArchetype(expr, context?.ArchetypeDisplayName);
        expr = AndOrCall.Replace(expr, "${word}_(");
        Parser.Node tree = Parser.Parse(expr) ?? throw Unported(effect, power, $"text that is not plain arithmetic ('{expr}')");
        return F32.Round(Evaluate(tree, effect, power));
    }

    /// <summary>
    /// Replaces each <c>source.owner&gt;arch(Name)</c>, a name of ASCII letters and white space, with 1 when it equals the
    /// build's archetype display name, ignoring case, and 0 otherwise, as Mids does; any other text is left as it is.
    /// </summary>
    /// <param name="expression">The expression text.</param>
    /// <param name="archetype">The build's archetype display name, or null when there is none.</param>
    /// <returns>The expression with the keyword replaced.</returns>
    internal static string ReplaceOwnerArchetype(string expression, string? archetype)
    {
        const string Prefix = "source.owner>arch(";
        StringBuilder result = new();
        int position = 0;
        for (int start = expression.IndexOf(Prefix, StringComparison.Ordinal); start >= 0; start = expression.IndexOf(Prefix, position, StringComparison.Ordinal))
        {
            int nameStart = start + Prefix.Length;
            int end = nameStart;
            while (end < expression.Length && (char.IsAsciiLetter(expression[end]) || char.IsWhiteSpace(expression[end])))
            {
                end++;
            }

            if (end == nameStart || end == expression.Length || expression[end] != ')')
            {
                result.Append(expression, position, start + 1 - position);
                position = start + 1;
                continue;
            }

            result.Append(expression, position, start - position).Append(string.Equals(archetype, expression[nameStart..end], StringComparison.OrdinalIgnoreCase) ? '1' : '0');
            position = end + 1;
        }

        return result.Append(expression, position, expression.Length - position).ToString();
    }

    /// <summary>A float32 as .NET formats it into a string: the shortest text that reads back to the same value.</summary>
    /// <param name="value">The value, quantized first.</param>
    /// <returns>The shortest round-trip text.</returns>
    internal static string FloatText(double value)
    {
        value = F32.Round(value);
        int digits = 0;
        string text;
        do
        {
            digits++;
            text = value.ToString("G" + digits.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        }
        while (BitConverter.DoubleToInt64Bits(F32.Round(double.Parse(text, CultureInfo.InvariantCulture))) != BitConverter.DoubleToInt64Bits(value));

        return text;
    }

    /// <summary>Double division as .NET does it: a zero divisor gives an infinity or NaN.</summary>
    private static double Divide(double dividend, double divisor)
    {
        if (!Exact.Same(divisor, 0))
        {
            return dividend / divisor;
        }

        return Exact.Same(dividend, 0) ? double.NaN : double.CopySign(double.PositiveInfinity, dividend);
    }

    private static double PyMin(double first, double second)
    {
        return second < first ? second : first;
    }

    private static double PyMax(double first, double second)
    {
        return second > first ? second : first;
    }

    private static double? Function(string name, double[] args)
    {
        return (name, args.Length) switch
        {
            ("eq", 2) => Flag(Math.Abs(args[0] - args[1]) < DoubleEpsilon),
            ("ne", 2) => Flag(Math.Abs(args[0] - args[1]) > DoubleEpsilon),
            ("gt", 2) => Flag(args[0] > args[1]),
            ("gte", 2) => Flag(args[0] >= args[1]),
            ("lt", 2) => Flag(args[0] < args[1]),
            ("lte", 2) => Flag(args[0] <= args[1]),
            ("minmax", 3) => MinMax(args[0], args[1], args[2]),
            ("and_", 2) => Flag(!Exact.Same(args[0], 0) && !Exact.Same(args[1], 0)),
            ("or_", 2) => Flag(!Exact.Same(args[0], 0) || !Exact.Same(args[1], 0)),
            _ => null,
        };
    }

    private static double Flag(bool condition)
    {
        return condition ? 1 : 0;
    }

    private static double MinMax(double value, double first, double second)
    {
        double high = first > second ? first : second;
        double low = first > second ? second : first;
        return PyMin(high, PyMax(low, value));
    }

    private static double Evaluate(Parser.Node node, Effect effect, Power power)
    {
        switch (node)
        {
            case Parser.Node.Number number:
                return number.Value;
            case Parser.Node.Binary { Operator: "+" or "-" or "*" or "/" } binary:
                double left = Evaluate(binary.Left, effect, power);
                double right = Evaluate(binary.Right, effect, power);
                return binary.Operator switch
                {
                    "+" => left + right,
                    "-" => left - right,
                    "*" => left * right,
                    _ => Divide(left, right),
                };
            case Parser.Node.Unary { Operator: "-" or "+" } unary:
                double operand = Evaluate(unary.Operand, effect, power);
                return string.Equals(unary.Operator, "-", StringComparison.Ordinal) ? -operand : operand;
            case Parser.Node.Call { Function: Parser.Node.Name name } call:
                double[] args = [.. call.Args.Select(arg => Evaluate(arg, effect, power))];
                return Function(name.Identifier, args) ?? throw Unported(effect, power, $"the term '{node}'");
            default:
                throw Unported(effect, power, $"the term '{node}'");
        }
    }

    private static NotSupportedException Unported(Effect effect, Power power, string what)
    {
        return new NotSupportedException(
            $"{ErrorCodes.E08}: cannot compute Mag for {power.FullName} effect {effect.Index.ToString(CultureInfo.InvariantCulture)}: the magnitude expression "
            + $"'{effect.ExprMagnitude}' uses {what}, which the expression evaluator does not port; "
            + "port that keyword or function against a Mids reference dump that exercises it");
    }
}
