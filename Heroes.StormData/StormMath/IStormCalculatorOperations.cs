namespace Heroes.StormData.StormMath;

/// <summary>
/// The operations <see cref="StormCalculator"/> works out an expression with, on a type of value.
/// It lets the same evaluation calculate the numbers or write out the formula.
/// </summary>
/// <typeparam name="T">The type of value.</typeparam>
internal interface IStormCalculatorOperations<T>
{
    /// <summary>
    /// Gets the value of a number written in the expression.
    /// </summary>
    /// <param name="number">The number.</param>
    /// <returns>The value.</returns>
    static abstract T FromNumber(double number);

    /// <summary>
    /// Negates a value.
    /// </summary>
    /// <param name="value">The value to negate.</param>
    /// <returns>The negated value.</returns>
    static abstract T Negate(T value);

    /// <summary>
    /// Applies an operator, as <paramref name="a"/> <paramref name="op"/> <paramref name="b"/>.
    /// </summary>
    /// <param name="op">The operator: +, -, * or /.</param>
    /// <param name="b">The value after the operator.</param>
    /// <param name="a">The value before the operator.</param>
    /// <returns>The result.</returns>
    static abstract T Apply(char op, T b, T a);
}
