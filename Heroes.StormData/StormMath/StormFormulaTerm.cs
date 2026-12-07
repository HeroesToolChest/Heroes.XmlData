namespace Heroes.StormData.StormMath;

/// <summary>
/// A part of a gamestring formula: its text and its value at level 0. A number that scales per level is written as <c>scaled(base,scaling)</c>,
/// e.g. <c>scaled(31,0.0400390625)*48</c>, where the scaling is the value the game stores.
/// </summary>
/// <remarks>
/// The game scales each number from the data on its own, one level at a time, and only then works out the expression,
/// so a formula is needed to work out the value at a level. Each operation is written in parentheses, since the game has no operator precedence.
/// </remarks>
internal readonly struct StormFormulaTerm
{
    /// <summary>
    /// The name of the function a scaled number is written with.
    /// </summary>
    public const string ScaledFunctionName = "scaled";

    /// <summary>
    /// Initializes a new instance of the <see cref="StormFormulaTerm"/> struct.
    /// </summary>
    /// <param name="value">The value at level 0.</param>
    /// <param name="text">The formula text.</param>
    public StormFormulaTerm(double value, string text)
    {
        Value = value;
        Text = text;
    }

    /// <summary>
    /// Gets the value at level 0. It decides a division by 0, which the game skips.
    /// </summary>
    public double Value { get; }

    /// <summary>
    /// Gets the formula text. Each operation is in parentheses, including the outermost one.
    /// </summary>
    public string Text { get; }

    /// <summary>
    /// Gets the term for a number that doesn't scale.
    /// </summary>
    /// <param name="number">The number.</param>
    /// <returns>The term.</returns>
    public static StormFormulaTerm FromNumber(double number) => new(number, MathHelpers.ToInvariantString(number));

    /// <summary>
    /// Gets the term for a number that scales per level, written as <c>scaled(base,scaling)</c>.
    /// </summary>
    /// <param name="number">The number at level 0.</param>
    /// <param name="scaling">The scaling as written in the data, e.g. 0.04. The formula has the value the game stores, e.g. 0.0400390625.</param>
    /// <returns>The term.</returns>
    public static StormFormulaTerm FromScaledNumber(double number, double scaling) =>
        new(number, $"{ScaledFunctionName}({MathHelpers.ToInvariantString(number)},{MathHelpers.ToInvariantStormFixedString(scaling)})");

    /// <summary>
    /// Applies an operator, as <paramref name="a"/> <paramref name="op"/> <paramref name="b"/>, the same way <see cref="StormCalculator"/> does.
    /// </summary>
    /// <param name="op">The operator: +, -, * or /.</param>
    /// <param name="b">The term after the operator.</param>
    /// <param name="a">The term before the operator.</param>
    /// <returns>The result.</returns>
    public static StormFormulaTerm Apply(char op, StormFormulaTerm b, StormFormulaTerm a)
    {
        // the game skips a division by 0, giving the number divided
        if (op == '/' && b.Value == 0)
            return a;

        double value = StormCalculator.ApplyOperator(op, b.Value, a.Value);

        // a negative term after an operator is put in parentheses, as some calculators don't read two operators in a row, e.g. 2--3
        string bText = b.Text.StartsWith('-') ? $"({b.Text})" : b.Text;

        return new StormFormulaTerm(value, $"({a.Text}{op}{bText})");
    }

    /// <summary>
    /// Gets the formula <paramref name="text"/> (see <see cref="Text"/>) without the parentheses around the whole formula,
    /// e.g. <c>scaled(31,0.0400390625)*48</c> rather than <c>(scaled(31,0.0400390625)*48)</c>.
    /// </summary>
    /// <param name="text">The formula text.</param>
    /// <returns>The formula text, without the outer parentheses.</returns>
    public static string GetFormula(string text)
    {
        if (text.Length < 2 || text[0] != '(' || text[^1] != ')')
            return text;

        // the first ( must close at the very end, as in (a*b) but not (a*b)+(c*d)
        int depth = 0;

        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '(')
            {
                depth++;
            }
            else if (text[i] == ')')
            {
                depth--;

                if (depth == 0 && i < text.Length - 1)
                    return text;
            }
        }

        return text[1..^1];
    }

    /// <summary>
    /// Negates the term.
    /// </summary>
    /// <returns>The negated term.</returns>
    public StormFormulaTerm Negate()
    {
        // a term starts with - only if it is a negative number or was negated, so taking the - off negates it
        string text = Text.StartsWith('-') ? Text[1..] : $"-{Text}";

        return new StormFormulaTerm(Value * -1, text);
    }
}
