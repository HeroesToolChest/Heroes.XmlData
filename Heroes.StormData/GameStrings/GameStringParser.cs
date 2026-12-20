using System.Runtime.CompilerServices;

namespace Heroes.StormData.GameStrings;

/// <summary>
/// Replaces the data tags (&lt;d ... /&gt;) in a gamestring with their values, in one pass over the text.
/// </summary>
internal sealed class GameStringParser
{
    // a value that scales is written as a level expression followed by a scaling token in its own tag, e.g. {{55:scaled(55.3,0.0400390625):0}}<c val="#ColorGray">~~0.04~~</c>.
    // the value is only written as a level expression, {{value:formula:precision}}, if the formula and precision are known
    private const string LevelExpressionStart = "{{";
    private const string LevelExpressionSeparator = ":";
    private const string LevelExpressionEnd = "}}";
    private const string ScalingTokenStart = "<c val=\"#ColorGray\">~~";
    private const string ScalingTokenEnd = "~~</c>";

    // most gamestrings fit in this, longer ones grow into a buffer rented from the array pool
    private const int StackBufferLength = 512;

    private readonly DataTagParser _dataTagParser;

    public GameStringParser(LayeredDataStorage layeredDataStorage)
    {
        _dataTagParser = new DataTagParser(layeredDataStorage);
    }

    /// <summary>
    /// Parses the data tags in <paramref name="text"/>, writing their numbers in the format of <paramref name="stormLocale"/>.
    /// </summary>
    /// <param name="text">The gamestring text.</param>
    /// <param name="stormLocale">The locale of the gamestring.</param>
    /// <returns>The parsed text.</returns>
    public string ParseText(ReadOnlySpan<char> text, StormLocale stormLocale)
    {
        int tagStart = IndexOfDataTag(text, 0);

        // nothing to replace
        if (tagStart < 0)
            return text.ToString();

        // the gamestring locale's format, used for the values written in the text (the scaling token is always in the invariant culture)
        DefaultInterpolatedStringHandler builder = new(0, 0, StormLocaleCulture.GetCultureInfo(stormLocale), stackalloc char[StackBufferLength]);
        int textStart = 0;

        while (tagStart >= 0)
        {
            builder.AppendFormatted(text[textStart..tagStart]);

            // the tag ends at the first '>', unless another tag starts first
            int endOffset = text[(tagStart + 1)..].IndexOfAny('<', '>');
            int end = endOffset < 0 ? text.Length : tagStart + 1 + endOffset;

            if (end < text.Length && text[end] == '>')
            {
                int tagEnd = end + 1;
                ValueScale valueScale = _dataTagParser.ParseDataTag(text[tagStart..tagEnd]);

                // a % right after a value that scales goes before its scaling token
                bool isPercent = valueScale.Scaling.HasValue && tagEnd < text.Length && text[tagEnd] == '%';

                AppendValue(ref builder, valueScale, isPercent);

                textStart = isPercent ? tagEnd + 1 : tagEnd;
            }
            else
            {
                // an unfinished tag is dropped, up to where the next tag starts or the text ends
                textStart = end;
            }

            tagStart = IndexOfDataTag(text, textStart);
        }

        builder.AppendFormatted(text[textStart..]);

        return builder.ToStringAndClear();
    }

    /// <summary>
    /// Appends <paramref name="valueScale"/> to <paramref name="builder"/>, with the scaling token (if any) after the value.
    /// </summary>
    /// <remarks>
    /// The value is what the tooltip shows, in the builder's format. The scaling token (~~x~~) is not shown by the game, it is for other tools to read,
    /// so it is always in the invariant culture. To work out the value at a level, a value that scales is written as a level expression, <c>{{value:formula:precision}}</c>:
    /// the value as the tooltip shows it, the formula of the data tag's expression, and the decimal places the formula's result is rounded to.
    /// The formula and precision are in the invariant culture, and the level expression is only written if both are known; otherwise the value is written on its own.
    /// The precision applies to the formula as a whole, not to each scaled number in it.
    /// The game scales each number from the data on its own, one level at a time, before working out the expression in decimals. Each scaled number is written
    /// as <c>scaled(base,scaling)</c>, with the scaling the game stores, and each operation is in parentheses. For example, Lúcio's Sound Barrier is
    /// <c>{{1488:scaled(31,0.0400390625)*48:0}}</c>: 31 is scaled to the level and then multiplied by 48, which scaling its value (1488) as a whole can't give.
    /// A % right after the value goes between the level expression and the scaling token.
    /// </remarks>
    /// <param name="builder">The builder to append to.</param>
    /// <param name="valueScale">The value and scaling to append.</param>
    /// <param name="isPercent">Whether a % is written between the value and its scaling token. Only used if there is a scaling.</param>
    internal static void AppendValue(ref DefaultInterpolatedStringHandler builder, ValueScale valueScale, bool isPercent)
    {
        if (valueScale.Scaling is not double scaling)
        {
            MathHelpers.AppendNumber(ref builder, valueScale.Value);
            return;
        }

        if (valueScale.Formula is not null && valueScale.Precision is int precision)
        {
            builder.AppendLiteral(LevelExpressionStart);
            MathHelpers.AppendNumber(ref builder, valueScale.Value);
            builder.AppendLiteral(LevelExpressionSeparator);
            builder.AppendLiteral(StormFormulaTerm.GetFormula(valueScale.Formula));
            builder.AppendLiteral(LevelExpressionSeparator);
            MathHelpers.AppendInvariantNumber(ref builder, precision);
            builder.AppendLiteral(LevelExpressionEnd);
        }
        else
        {
            MathHelpers.AppendNumber(ref builder, valueScale.Value);
        }

        if (isPercent)
            builder.AppendLiteral("%");

        builder.AppendLiteral(ScalingTokenStart);
        MathHelpers.AppendInvariantNumber(ref builder, scaling);
        builder.AppendLiteral(ScalingTokenEnd);
    }

    // finds the next "<d " (or "<D ") in text, starting at start
    private static int IndexOfDataTag(ReadOnlySpan<char> text, int start)
    {
        while (start < text.Length)
        {
            int offset = text[start..].IndexOf('<');
            if (offset < 0)
                return -1;

            int index = start + offset;

            if (index + 2 < text.Length && (text[index + 1] == 'd' || text[index + 1] == 'D') && text[index + 2] == ' ')
                return index;

            start = index + 1;
        }

        return -1;
    }
}
