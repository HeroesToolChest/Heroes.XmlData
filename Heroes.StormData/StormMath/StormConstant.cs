namespace Heroes.StormData.StormMath;

/// <summary>
/// Gets the values of <c>const</c> elements. A const is stored as it is written and is only evaluated where it is used
/// (in the attribute value of an element, an expression, or a gamestring), so a const can refer to one that is defined after it.
/// The evaluated value is not stored, so a const is evaluated each time it is used.
/// </summary>
internal static class StormConstant
{
    // a const that refers to itself, directly or through other consts, is stopped at this depth
    private const int MaxDepth = 64;

    [ThreadStatic]
    private static int _depth;

    /// <summary>
    /// Tries to get the value of the const with the <c>id</c> of <paramref name="id"/>.
    /// </summary>
    /// <param name="layeredElementCache">The element data of the data storages, used to find the const and the consts it refers to.</param>
    /// <param name="id">The <c>id</c> of the const, including the <c>$</c> (e.g. <c>$XalatathShadowMarkOuterDamage</c>).</param>
    /// <param name="value">When this method returns, contains the value of the const (see <see cref="GetValue"/>), if found; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if the const was found; otherwise, <see langword="false"/>.</returns>
    public static bool TryGetValue(LayeredElementCache layeredElementCache, ReadOnlySpan<char> id, [NotNullWhen(true)] out string? value)
    {
        if (!layeredElementCache.TryGetFirstStormXmlConstElementById(id, out StormXmlConstElement? stormXmlConstElement))
        {
            value = null;
            return false;
        }

        value = GetValue(layeredElementCache, stormXmlConstElement);
        return true;
    }

    /// <summary>
    /// Gets the value of <paramref name="stormXmlConstElement"/>.
    /// <para>
    /// If it has <c>evaluateAsExpression="1"</c>, its value is evaluated as a prefix notation expression, with the consts it refers to evaluated as well.
    /// Like any calculated value, the result is what the game stores (see <see cref="MathHelpers.ToStormFixedValue(double)"/>).
    /// Otherwise its value is returned as it is written, e.g. <c>1330</c> or <c>AMFilterWeapon00</c>.
    /// </para>
    /// </summary>
    /// <param name="layeredElementCache">The element data of the data storages, used to find the consts it refers to.</param>
    /// <param name="stormXmlConstElement">The const element.</param>
    /// <returns>The value of the const. An expression that refers back to itself is evaluated as <c>0</c>.</returns>
    /// <exception cref="System.Data.SyntaxErrorException">The value is not a valid expression.</exception>
    public static string GetValue(LayeredElementCache layeredElementCache, StormXmlConstElement stormXmlConstElement)
    {
        string value = stormXmlConstElement.Value;

        if (!stormXmlConstElement.EvaluateAsExpression || string.IsNullOrWhiteSpace(value))
            return value;

        if (_depth >= MaxDepth)
            return "0";

        _depth++;

        try
        {
            return MathHelpers.ToStormFixedValue(StormPrefixNotation.Compute(layeredElementCache, value)).ToString(CultureInfo.InvariantCulture);
        }
        finally
        {
            _depth--;
        }
    }
}
