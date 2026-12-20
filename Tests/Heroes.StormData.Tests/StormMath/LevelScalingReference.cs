namespace Heroes.StormData.StormMath.Tests;

/// <summary>
/// A reference implementation, for tests only, of how the game works out a level-scaled value at a hero level,
/// as described in the Heroes.LocaleText README ("Calculating the Value at a Level"). Heroes.StormData writes the
/// level expression of each value that scales (<c>{{value:formula:precision}}</c>) but never works out a value at a level itself, so this checks
/// that what it writes gives the values the game shows.
/// </summary>
/// <remarks>
/// The game stores numbers as fixed-point, in steps of 1/4096. A scaled value starts at its base rounded to the nearest step,
/// then for each level it is multiplied by 1 + scaling and rounded down to a step.
/// <para>
/// A regen rate is stored per game loop and scaled its own way, which HDP writes as <c>scaledRegen(base,scaling)</c> in its hero and unit data,
/// e.g. <c>scaledRegen(0.1875,0.0400390625)*16</c> (see <see cref="ScaledRegen(double, double, int)"/>). The gamestrings only have <c>scaled</c>.
/// </para>
/// </remarks>
internal static class LevelScalingReference
{
    // HDP's function for a regen rate per game loop; Heroes.StormData doesn't write it
    private const string ScaledRegenFunctionName = "scaledRegen";

    // the game stores numbers in steps of 1/4096 (fixed-point 20.12)
    private const int StepShift = 12;
    private const long StepsPerOne = 1L << StepShift;

    // life regen is stored per game loop, and there are 16 game loops a second
    private const long GameLoopsPerSecond = 16;

    /// <summary>
    /// Gets <paramref name="value"/> in steps of 1/4096, rounded to the nearest step, halves away from zero,
    /// the same as <see cref="MathHelpers.ToStormFixedLiteralValue(double)"/>.
    /// </summary>
    /// <param name="value">The value as written in the data.</param>
    /// <returns>The number of steps.</returns>
    public static long ToSteps(double value) => (long)Math.Round(value * StepsPerOne, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Scales <paramref name="steps"/> one level at a time, rounding down to a step each level.
    /// </summary>
    /// <param name="steps">The value at level 0, in steps.</param>
    /// <param name="scaling">The scaling, as written in the data (0.04) or as stored (0.0400390625); both are the same step.</param>
    /// <param name="level">The hero level.</param>
    /// <returns>The value at <paramref name="level"/>, in steps.</returns>
    public static long ScaleSteps(long steps, double scaling, int level)
    {
        long scalingSteps = ToSteps(scaling);

        // an arithmetic shift rounds down (towards negative infinity), the same as the game
        for (int i = 0; i < level; i++)
            steps = (steps * (StepsPerOne + scalingSteps)) >> StepShift;

        return steps;
    }

    /// <summary>
    /// Gets the value of <c>scaled(base,scaling)</c> at <paramref name="level"/>.
    /// </summary>
    /// <param name="baseValue">The value at level 0.</param>
    /// <param name="scaling">The scaling.</param>
    /// <param name="level">The hero level.</param>
    /// <returns>The scaled value.</returns>
    public static double Scaled(double baseValue, double scaling, int level) => (double)ScaleSteps(ToSteps(baseValue), scaling, level) / StepsPerOne;

    /// <summary>
    /// Scales a regen rate per game loop, <paramref name="perGameLoopSteps"/>, one level at a time: at each level, the rate times 16 is
    /// scaled and rounded down to a step, then divided by 16 and rounded toward zero to a step.
    /// </summary>
    /// <remarks>
    /// For a positive rate this is the same as <see cref="ScaleSteps(long, double, int)"/>. For a negative rate the two roundings go opposite ways,
    /// down (away from zero) and then back toward zero, so it isn't, e.g. Zagara's Hydralisk (-50, 0.045) shows -186.77 at level 30,
    /// where <see cref="ScaleSteps(long, double, int)"/> gives -186.96.
    /// </remarks>
    /// <param name="perGameLoopSteps">The rate per game loop at level 0, in steps.</param>
    /// <param name="scaling">The scaling, as written in the data (0.04) or as stored (0.0400390625); both are the same step.</param>
    /// <param name="level">The hero level.</param>
    /// <returns>The rate per game loop at <paramref name="level"/>, in steps.</returns>
    public static long ScaleRegenSteps(long perGameLoopSteps, double scaling, int level)
    {
        long multiplier = StepsPerOne + ToSteps(scaling);

        // an arithmetic shift rounds down (towards negative infinity), and C# integer division rounds toward zero
        for (int i = 0; i < level; i++)
            perGameLoopSteps = ((perGameLoopSteps * GameLoopsPerSecond * multiplier) >> StepShift) / GameLoopsPerSecond;

        return perGameLoopSteps;
    }

    /// <summary>
    /// Gets the value of <c>scaledRegen(base,scaling)</c> at <paramref name="level"/>, a regen rate per game loop scaled the way the game scales it
    /// (see <see cref="ScaleRegenSteps(long, double, int)"/>).
    /// </summary>
    /// <param name="baseValue">The rate per game loop at level 0.</param>
    /// <param name="scaling">The scaling.</param>
    /// <param name="level">The hero level.</param>
    /// <returns>The scaled rate per game loop.</returns>
    public static double ScaledRegen(double baseValue, double scaling, int level) => (double)ScaleRegenSteps(ToSteps(baseValue), scaling, level) / StepsPerOne;

    /// <summary>
    /// Gets the value a formula shows at <paramref name="level"/>: the formula worked out with each <c>scaled()</c> and <c>scaledRegen()</c> at the level,
    /// rounded to <paramref name="precision"/> decimal places, halves to even.
    /// </summary>
    /// <param name="formula">The formula, e.g. the formula of a tooltip's level expression <c>{{1488:scaled(31,0.0400390625)*48:0}}</c>, or HDP's <c>scaledRegen(0.1875,0.0400390625)*16</c>.</param>
    /// <param name="precision">The decimal places, e.g. the precision of a tooltip's level expression, or 2 for regen.</param>
    /// <param name="level">The hero level.</param>
    /// <returns>The value shown.</returns>
    public static double FormulaValue(string formula, int precision, int level) =>
        Math.Round(new FormulaEvaluator(formula, level).Evaluate(), precision, MidpointRounding.ToEven);

    /// <summary>
    /// Gets the value a tooltip shows at <paramref name="level"/>: the formula worked out with each <c>scaled()</c> at the level,
    /// rounded to <paramref name="precision"/> decimal places, halves to even.
    /// </summary>
    /// <param name="formula">The formula of the tooltip's level expression, e.g. <c>scaled(31,0.0400390625)*48</c>.</param>
    /// <param name="precision">The precision of the tooltip's level expression.</param>
    /// <param name="level">The hero level.</param>
    /// <returns>The value shown.</returns>
    public static double TooltipValue(string formula, int precision, int level) => FormulaValue(formula, precision, level);

    /// <summary>
    /// Gets the hero life shown at <paramref name="level"/>: the scaled life, rounded up.
    /// </summary>
    /// <param name="baseLife">The <c>LifeMax</c>.</param>
    /// <param name="scaling">The life scaling.</param>
    /// <param name="level">The hero level.</param>
    /// <returns>The life shown.</returns>
    public static double Life(double baseLife, double scaling, int level) => Math.Ceiling(Scaled(baseLife, scaling, level));

    /// <summary>
    /// Gets the life regen per second shown at <paramref name="level"/>. The regen is stored per game loop: the per-second value
    /// rounded to the nearest step, then divided by 16 and rounded toward zero to a step. At each level, the regen per game loop
    /// times 16 is scaled and rounded down to a step, then divided by 16 and rounded toward zero to a step. It is shown
    /// as a per-second value (times 16) rounded to 2 decimal places, halves to even.
    /// </summary>
    /// <remarks>
    /// This is HDP's <c>scaledRegen(base,scaling)*16</c>, with the base worked out from the per-second rate (see <see cref="ScaleRegenSteps(long, double, int)"/>).
    /// </remarks>
    /// <param name="baseRegenPerSecond">The <c>LifeRegenRate</c>, per second.</param>
    /// <param name="scaling">The life regen scaling.</param>
    /// <param name="level">The hero level.</param>
    /// <returns>The life regen per second shown.</returns>
    public static double LifeRegen(double baseRegenPerSecond, double scaling, int level)
    {
        // C# integer division rounds toward zero
        long perGameLoopSteps = ToSteps(baseRegenPerSecond) / GameLoopsPerSecond;
        long scaledSteps = ScaleRegenSteps(perGameLoopSteps, scaling, level);

        return Math.Round((double)(scaledSteps * GameLoopsPerSecond) / StepsPerOne, 2, MidpointRounding.ToEven);
    }

    /// <summary>
    /// Gets the attack damage shown at <paramref name="level"/>: the scaled damage, rounded to 1 decimal place.
    /// </summary>
    /// <param name="baseDamage">The weapon damage.</param>
    /// <param name="scaling">The damage scaling.</param>
    /// <param name="level">The hero level.</param>
    /// <returns>The attack damage shown.</returns>
    public static double AttackDamage(double baseDamage, double scaling, int level) => Math.Round(Scaled(baseDamage, scaling, level), 1, MidpointRounding.ToEven);

    /// <summary>
    /// Gets the shields shown at <paramref name="level"/>: the scaled shields, rounded down.
    /// </summary>
    /// <param name="baseShields">The <c>ShieldsMax</c>.</param>
    /// <param name="scaling">The shields scaling.</param>
    /// <param name="level">The hero level.</param>
    /// <returns>The shields shown.</returns>
    public static double Shields(double baseShields, double scaling, int level) => Math.Floor(Scaled(baseShields, scaling, level));

    // works out a formula with the usual operator precedence: numbers, scaled(base,scaling), scaledRegen(base,scaling), + - * /, unary minus and parentheses
    private ref struct FormulaEvaluator
    {
        private readonly ReadOnlySpan<char> _formula;
        private readonly int _level;
        private int _position;

        public FormulaEvaluator(ReadOnlySpan<char> formula, int level)
        {
            _formula = formula;
            _level = level;
        }

        public double Evaluate()
        {
            double value = ParseExpression();

            if (_position != _formula.Length)
                throw new FormatException($"Unexpected '{_formula[_position]}' at {_position} in {_formula}");

            return value;
        }

        private double ParseExpression()
        {
            double value = ParseTerm();

            while (_position < _formula.Length && _formula[_position] is '+' or '-')
            {
                char op = _formula[_position++];
                double right = ParseTerm();

                value = op == '+' ? value + right : value - right;
            }

            return value;
        }

        private double ParseTerm()
        {
            double value = ParseFactor();

            while (_position < _formula.Length && _formula[_position] is '*' or '/')
            {
                char op = _formula[_position++];
                double right = ParseFactor();

                value = op == '*' ? value * right : value / right;
            }

            return value;
        }

        private double ParseFactor()
        {
            if (Peek() == '-')
            {
                _position++;
                return -ParseFactor();
            }

            if (Peek() == '(')
            {
                _position++;
                double value = ParseExpression();
                Expect(')');

                return value;
            }

            if (_formula[_position..].StartsWith($"{StormFormulaTerm.ScaledFunctionName}("))
            {
                _position += StormFormulaTerm.ScaledFunctionName.Length + 1;

                double baseValue = ParseNumber();
                Expect(',');
                double scaling = ParseNumber();
                Expect(')');

                return Scaled(baseValue, scaling, _level);
            }

            if (_formula[_position..].StartsWith($"{ScaledRegenFunctionName}("))
            {
                _position += ScaledRegenFunctionName.Length + 1;

                double baseValue = ParseNumber();
                Expect(',');
                double scaling = ParseNumber();
                Expect(')');

                return ScaledRegen(baseValue, scaling, _level);
            }

            return ParseNumber();
        }

        private double ParseNumber()
        {
            int start = _position;

            if (Peek() == '-')
                _position++;

            while (_position < _formula.Length && (char.IsAsciiDigit(_formula[_position]) || _formula[_position] == '.'))
                _position++;

            return double.Parse(_formula[start.._position], NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
        }

        private void Expect(char expected)
        {
            if (Peek() != expected)
                throw new FormatException($"Expected '{expected}' at {_position} in {_formula}");

            _position++;
        }

        private readonly char Peek() => _position < _formula.Length ? _formula[_position] : '\0';
    }
}
