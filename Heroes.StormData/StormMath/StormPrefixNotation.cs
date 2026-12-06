using System.Data;

namespace Heroes.StormData.StormMath;

internal static class StormPrefixNotation
{
    // Each number in the expression (a literal, such as 0.3, or the value of a const it refers to) is first rounded to its nearest fixed-point step of 1/4096,
    // as the game stores it, and the calculation is done with those values, e.g. -(0.3 1) is 1229/4096 - 1, which is -2867/4096 (-0.69995). -0.7 as written
    // would round down to -2868/4096 (-0.7002) instead.
    // This was checked in game: Yrel's Righteous Hammer and Vindication tooltips match this, and not a calculation with the numbers as written.
    // The result is not rounded here, the caller rounds it down to a step (see MathHelpers.ToStormFixedValue). Rounding it to a number of decimal places
    // first would move an exact step to a different one, e.g. -0.300048828125 (-1229/4096) to -0.300049, which rounds down to -1230/4096.
    public static double Compute(LayeredElementCache layeredElementCache, ReadOnlySpan<char> expression)
    {
        try
        {
            return Evaluate(layeredElementCache, expression);
        }
        catch (Exception ex)
        {
            throw new SyntaxErrorException($"Syntax error in expression: {expression}", ex);
        }
    }

    // rounds to 6 decimal places, so floor and round are not thrown off by floating-point noise,
    // e.g. *(/(1 49) 49) is 0.9999999999999999, which would floor to 0 instead of 1
    private static double RemoveFloatingPointNoise(double value) =>
        Math.Round(value, StormCalculator.MaxFractionalDigits, StormCalculator.MaxFractionalMidpointRoundingMode);

    private static double Evaluate(LayeredElementCache layeredElementCache, ReadOnlySpan<char> expression)
    {
        char firstChar = expression[0];

        if (StormCalculator.IsOperator(firstChar) && expression.Length > 1 && expression[1] == '(')
        {
            GetParameters(layeredElementCache, expression, 1, out double firstParam, out double secondParam);

            return StormCalculator.ApplyOperator(firstChar, secondParam, firstParam);
        }
        else if (firstChar == '$')
        {
            // the const is evaluated here, as consts are stored as they are written
            if (StormConstant.TryGetValue(layeredElementCache, expression, out string? constValue))
                return ParseConstValue(constValue);
            else
                return 0;
        }

        // plain decimals take the fast path, functions are checked before the slower double.TryParse, which is left for other number forms
        if (StormCalculator.TryParseExactDecimal(expression, out double value))
        {
            return MathHelpers.ToStormFixedLiteralValue(value);
        }
        else if (expression.StartsWith("negate", StringComparison.OrdinalIgnoreCase))
        {
            ReadOnlySpan<char> valueToBeNegatedSpan = expression[7..^1];  // removed negate( and )

            return Evaluate(layeredElementCache, valueToBeNegatedSpan) * -1;
        }
        else if (expression.StartsWith("round", StringComparison.OrdinalIgnoreCase))
        {
            ReadOnlySpan<char> valueToBeRoundedSpan = expression[6..^1];  // removed round( and )

            return Math.Round(RemoveFloatingPointNoise(Evaluate(layeredElementCache, valueToBeRoundedSpan)));
        }
        else if (expression.StartsWith("floor", StringComparison.OrdinalIgnoreCase))
        {
            ReadOnlySpan<char> valueToBeFlooredSpan = expression[6..^1];  // removed floor( and )

            return Math.Floor(RemoveFloatingPointNoise(Evaluate(layeredElementCache, valueToBeFlooredSpan)));
        }
        else if (expression.StartsWith("max", StringComparison.OrdinalIgnoreCase))
        {
            GetParameters(layeredElementCache, expression, expression.IndexOf('('), out double firstParam, out double secondParam);

            return Math.Max(firstParam, secondParam);
        }
        else if (expression.StartsWith("min", StringComparison.OrdinalIgnoreCase))
        {
            GetParameters(layeredElementCache, expression, expression.IndexOf('('), out double firstParam, out double secondParam);

            return Math.Min(firstParam, secondParam);
        }
        else if (double.TryParse(expression, NumberStyles.Float, CultureInfo.InvariantCulture, out value)) // other number forms, e.g. 1e5
        {
            return MathHelpers.ToStormFixedLiteralValue(value);
        }
        else if (firstChar == '-' && expression.Length > 1)
        {
            // a minus sign before an operand that is not a number, e.g. -$ThrallEchooftheElementsStackLossOnDeath or -round(5.5).
            // a minus sign followed by ( is the subtraction operator, which is handled above
            return Evaluate(layeredElementCache, expression[1..]) * -1;
        }

        return 0;
    }

    // Splits the two space separated parameters inside the parentheses that open at openIndex, e.g. +(*(2 3) 4) into *(2 3) and 4.
    // Finds the split and the closing parenthesis in a single pass.
    private static void GetParameters(LayeredElementCache layeredElementCache, ReadOnlySpan<char> expression, int openIndex, out double firstParam, out double secondParam)
    {
        if (openIndex < 0)
            throw new FormatException("Missing an opening parenthesis.");

        int splitIndex = -1;
        int parenthesis = 0;

        for (int i = openIndex + 1; i < expression.Length; i++)
        {
            char token = expression[i];

            if (token == '(')
            {
                parenthesis++;
            }
            else if (token == ')')
            {
                if (parenthesis == 0)
                {
                    // the first parameter can't be empty
                    if (splitIndex <= openIndex + 1)
                        throw new FormatException("Expected two parameters separated by a space.");

                    firstParam = Evaluate(layeredElementCache, expression[(openIndex + 1)..splitIndex]);
                    secondParam = Evaluate(layeredElementCache, expression[(splitIndex + 1)..i]);

                    return;
                }

                parenthesis--;
            }
            else if (token == ' ' && parenthesis == 0 && splitIndex < 0)
            {
                splitIndex = i;
            }
        }

        throw new FormatException("Missing a closing parenthesis.");
    }

    // the value of a const, rounded to its nearest fixed-point step as any number in an expression (a const that is an expression is already a step),
    // with plain decimals taking the fast path
    private static double ParseConstValue(string value)
    {
        if (StormCalculator.TryParseExactDecimal(value, out double result))
            return MathHelpers.ToStormFixedLiteralValue(result);

        return MathHelpers.ToStormFixedLiteralValue(double.Parse(value, CultureInfo.InvariantCulture));
    }
}
