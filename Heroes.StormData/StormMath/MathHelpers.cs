using System.Runtime.CompilerServices;

namespace Heroes.StormData.StormMath;

internal static class MathHelpers
{
    /// <summary>
    /// The format numbers are written in, in gamestrings. It is fixed-point, so never exponent notation,
    /// with up to 6 decimal places (<see cref="StormCalculator.MaxFractionalDigits"/>) and trailing zeros dropped.
    /// Rounding to 6 decimal places also drops floating-point noise.
    /// </summary>
    public const string NumberFormat = "0.######";

    /// <summary>
    /// The format a fixed-point value is written in. It has up to 12 decimal places, so any step of 1/4096 is written exactly, with trailing zeros dropped.
    /// </summary>
    public const string StormFixedNumberFormat = "0.############";

    // the game stores numbers as fixed-point (20.12), so each step is 1/4096
    private const decimal StormFixedScale = 4096m;

    // 1/4096 has 12 decimal places, so every step can be written with at most 12
    private const int StormFixedMaxDecimalPlaces = 12;

    // larger than any game value, keeps the conversion to decimal and long from overflowing
    private const double StormFixedMaxMagnitude = 1e12;

    // more than the longest number written in NumberFormat or StormFixedNumberFormat, e.g. -999999.999999 or -999999999999.999999999999
    private const int InvariantNumberBufferLength = 32;

    // a normalized number at least this large (either sign) is written without an exponent by the default format, which writes it from 1e-5 down
    private const double MinShortestFormatSize = 1e-4;

    /// <summary>
    /// Appends <paramref name="number"/> in <see cref="NumberFormat"/> to <paramref name="builder"/>, in the culture the builder was created with.
    /// The number is first normalized (see <see cref="Normalize"/>).
    /// </summary>
    /// <param name="builder">The builder to append to. It must be created with a culture, otherwise the current culture is used.</param>
    /// <param name="number">The number to append.</param>
    public static void AppendNumber(ref DefaultInterpolatedStringHandler builder, double number)
    {
        double normalized = Normalize(number);

        builder.AppendFormatted(normalized, GetNormalizedNumberFormat(normalized));
    }

    /// <summary>
    /// Appends <paramref name="number"/> in <see cref="NumberFormat"/> to <paramref name="builder"/>, always in the invariant culture,
    /// whatever culture the builder was created with. For numbers that are data rather than text, such as an attribute value.
    /// The number is first normalized (see <see cref="Normalize"/>).
    /// </summary>
    /// <param name="builder">The builder to append to.</param>
    /// <param name="number">The number to append.</param>
    public static void AppendInvariantNumber(ref DefaultInterpolatedStringHandler builder, double number)
    {
        double normalized = Normalize(number);

        AppendInvariant(ref builder, normalized, GetNormalizedNumberFormat(normalized));
    }

    /// <summary>
    /// Gets <paramref name="number"/> as <see cref="AppendInvariantNumber"/> writes it, normalized and in the invariant culture.
    /// </summary>
    /// <param name="number">The number.</param>
    /// <returns>The number as text.</returns>
    public static string ToInvariantString(double number)
    {
        double normalized = Normalize(number);

        return normalized.ToString(GetNormalizedNumberFormat(normalized), CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Gets the value the game stores for <paramref name="number"/> (see <see cref="ToStormFixedLiteralValue"/>), in <see cref="StormFixedNumberFormat"/>
    /// and always in the invariant culture, so the stored value is written exactly, e.g. 0.04 is 0.0400390625.
    /// </summary>
    /// <param name="number">The number as written in the data.</param>
    /// <returns>The stored value as text.</returns>
    public static string ToInvariantStormFixedString(double number)
    {
        double storedValue = ToStormFixedLiteralValue(number);

        // -0 (e.g. from a tiny negative number) would otherwise be written as "-0"
        return (storedValue == 0 ? 0 : storedValue).ToString(StormFixedNumberFormat, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Gets <paramref name="number"/> as <see cref="AppendNumber"/> writes it: limited to <see cref="ValueScale.MaxValueSize"/>, either sign,
    /// rounded to 6 decimal places, and with -0 turned into 0.
    /// </summary>
    /// <param name="number">The number to normalize.</param>
    /// <returns>The normalized number.</returns>
    public static double Normalize(double number)
    {
        double clamped = Math.Clamp(number, -ValueScale.MaxValueSize, ValueScale.MaxValueSize);
        double rounded = Math.Round(clamped, StormCalculator.MaxFractionalDigits, StormCalculator.MaxFractionalMidpointRoundingMode);

        return rounded == 0 ? 0 : rounded;
    }

    /// <summary>
    /// Gets the value the game stores for the result of a calculation, such as a <c>const</c> with an expression.
    /// The result is rounded down to a fixed-point step of 1/4096, then written as the shortest decimal that converts back
    /// (rounding to the nearest step) to that same step. For example, 1.1/33 is 4506/4096 / 33 (0.03333...), which is 136/4096, written as 0.0332.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The numbers in the calculation must already be their stored values (see <see cref="ToStormFixedLiteralValue"/>), as the game calculates with those.
    /// </para>
    /// <para>
    /// Numbers that are written as is in the data (not calculated) keep their exact value, so this is only for calculated values.
    /// </para>
    /// </remarks>
    /// <param name="number">The calculated number.</param>
    /// <returns>The stored value of <paramref name="number"/>.</returns>
    public static double ToStormFixedValue(double number)
    {
        if (!double.IsFinite(number) || Math.Abs(number) >= StormFixedMaxMagnitude)
            return number;

        // rounded down (towards negative infinity), e.g. -0.3 is -1228.8 steps, which is -1229.
        // This is done in double, as 4096 is a power of 2 and the multiplication is exact. Converting to decimal first would round to 15 significant digits,
        // which can move an exact step to the one below, e.g. -1000.000244140625 (-4096001/4096) to -1000.00024414063.
        long step = (long)Math.Floor(number * (double)StormFixedScale);

        for (int decimalPlaces = 0; decimalPlaces <= StormFixedMaxDecimalPlaces; decimalPlaces++)
        {
            decimal candidate = Math.Round(step / StormFixedScale, decimalPlaces, MidpointRounding.AwayFromZero);

            if ((long)Math.Round(candidate * StormFixedScale, MidpointRounding.AwayFromZero) == step)
                return (double)candidate;
        }

        return (double)(step / StormFixedScale);
    }

    /// <summary>
    /// Gets the exact value the game stores for a number written as is in the data, such as a level scaling of 0.04.
    /// The number is rounded to the nearest fixed-point step of 1/4096, e.g. 0.04 is 163.84 steps, stored as 164/4096, which is 0.0400390625.
    /// </summary>
    /// <remarks>
    /// For a calculated value, see <see cref="ToStormFixedValue"/> instead.
    /// </remarks>
    /// <param name="number">The number as written in the data.</param>
    /// <returns>The stored value of <paramref name="number"/>.</returns>
    public static double ToStormFixedLiteralValue(double number)
    {
        if (!double.IsFinite(number) || Math.Abs(number) >= StormFixedMaxMagnitude)
            return number;

        // 4096 is a power of 2, so multiplying and dividing by it is exact
        double scale = (double)StormFixedScale;

        return Math.Round(number * scale, MidpointRounding.AwayFromZero) / scale;
    }

    // the format that writes a normalized number the same as NumberFormat, but faster: NumberFormat is a custom format, which formats a double the slow way.
    // A number rounded to 6 decimal places is written by the default format (the shortest text that reads back as the same double) as that decimal,
    // with trailing zeros dropped, which is what NumberFormat writes. Only a number small enough to be written with an exponent needs NumberFormat
    private static string? GetNormalizedNumberFormat(double normalized) => normalized == 0 || Math.Abs(normalized) >= MinShortestFormatSize ? null : NumberFormat;

    private static void AppendInvariant(ref DefaultInterpolatedStringHandler builder, double number, string? format)
    {
        Span<char> buffer = stackalloc char[InvariantNumberBufferLength];

        if (number.TryFormat(buffer, out int charsWritten, format, CultureInfo.InvariantCulture))
            builder.AppendFormatted(buffer[..charsWritten]);
        else
            builder.AppendLiteral(number.ToString(format, CultureInfo.InvariantCulture)); // too long for the buffer, e.g. 1e100
    }
}
