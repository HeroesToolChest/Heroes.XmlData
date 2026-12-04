namespace Heroes.StormData.Xml.Members;

/// <summary>
/// Represents a value for an XML element or attribute.
/// </summary>
public readonly struct StormXmlValue
{
    private readonly string? _rawValue;
    private readonly StormXmlMember _rootMember;

    // the id that ##id## is replaced with, once the value is inherited through a non-default element; otherwise null, and the root member's id is used
    private readonly string? _fixedId;

    internal StormXmlValue(string rawValue, StormXmlMember rootMember)
        : this(rawValue, rootMember, null)
    {
    }

    private StormXmlValue(string? rawValue, StormXmlMember rootMember, string? fixedId)
    {
        _rawValue = rawValue;
        _rootMember = rootMember;
        _fixedId = fixedId;
    }

    /// <summary>
    /// Gets a value indicating whether a value was set.
    /// <para>
    /// An attribute set to an empty string, such as <c>Link=""</c>, still has a value.
    /// Use this to tell it apart from a missing value, since <see cref="RawValue"/> is empty for both.
    /// </para>
    /// </summary>
    public bool HasValue => _rawValue is not null;

    /// <summary>
    /// Gets the value before token replacement, or an empty string if there is no value.
    /// <para>
    /// <c>##name##</c> tokens are kept as written. <c>$</c> constant expressions have already been evaluated.
    /// </para>
    /// </summary>
    public string RawValue => _rawValue ?? string.Empty;

    /// <summary>
    /// Implicitly converts a <see cref="StormXmlValue"/> to a <see cref="string"/> by returning <see cref="RawValue"/>.
    /// Tokens are not replaced; use <see cref="GetString"/> for that.
    /// </summary>
    /// <param name="stormValue">The <see cref="StormXmlValue"/> to convert.</param>
    public static implicit operator string(StormXmlValue stormValue) => stormValue.RawValue;

    /// <summary>
    /// Determines whether two <see cref="StormXmlValue"/> instances have the same raw value (ordinal, case-sensitive).
    /// A missing value is only equal to another missing value, not to an empty one. Token replacement is not applied.
    /// </summary>
    /// <param name="left">The first <see cref="StormXmlValue"/> to compare.</param>
    /// <param name="right">The second <see cref="StormXmlValue"/> to compare.</param>
    /// <returns><see langword="true"/> if both instances have the same raw value; otherwise, <see langword="false"/>.</returns>
    public static bool operator ==(StormXmlValue left, StormXmlValue right)
    {
        return left.Equals(right);
    }

    /// <summary>
    /// Determines whether two <see cref="StormXmlValue"/> instances have different raw values (ordinal, case-sensitive).
    /// A missing value is not equal to an empty one. Token replacement is not applied.
    /// </summary>
    /// <param name="left">The first <see cref="StormXmlValue"/> to compare.</param>
    /// <param name="right">The second <see cref="StormXmlValue"/> to compare.</param>
    /// <returns><see langword="true"/> if the instances have different raw values; otherwise, <see langword="false"/>.</returns>
    public static bool operator !=(StormXmlValue left, StormXmlValue right)
    {
        return !(left == right);
    }

    /// <summary>
    /// Gets the value with each <c>##name##</c> replaced by the value of the root element's member with that name,
    /// such as a <c>&lt;?token?&gt;</c> or the <c>id</c> attribute. A <c>##name##</c> with no match is left as written.
    /// <para>
    /// <c>##id##</c> is the <c>id</c> of the first element that is not a default element (<c>default="1"</c>) in the parent chain that has this value.
    /// For example, a <c>Button/Tooltip/##id##</c> value from <c>&lt;CButton default="1"&gt;</c> is <c>Button/Tooltip/SummonMount</c>
    /// in <c>SummonMount</c> and in each child of <c>SummonMount</c>, and a child's own value with <c>##id##</c> uses the child's <c>id</c>.
    /// </para>
    /// </summary>
    /// <returns>The value with tokens replaced, or an empty string if there is no value.</returns>
    public string GetString()
    {
        return StormXmlTokenReplacer.Replace(RawValue, new RootMemberTokenValueLookup(_rootMember, _fixedId));
    }

    /// <summary>
    /// Gets the value as a <see cref="double"/>.
    /// <para>
    /// This parses <see cref="RawValue"/>.
    /// </para>
    /// </summary>
    /// <returns>The value as a <see cref="double"/>.</returns>
    /// <exception cref="HeroesStormDataException">Thrown when the value cannot be converted to a <see cref="double"/>.</exception>
    public double GetDouble()
    {
        try
        {
            return double.Parse(RawValue, NumberStyles.Float, CultureInfo.InvariantCulture);
        }
        catch (FormatException ex)
        {
            throw new HeroesStormDataException($"Could not convert value '{RawValue}' to a double.", ex);
        }
    }

    /// <summary>
    /// Tries to get the value as a <see cref="double"/>.
    /// <para>
    /// This parses <see cref="RawValue"/>.
    /// </para>
    /// </summary>
    /// <param name="value">When this method returns, contains the value as a <see cref="double"/> if the conversion succeeded, otherwise <c>0</c>.</param>
    /// <returns><see langword="true"/> if the value can be converted to a <see cref="double"/>, otherwise <see langword="false"/>.</returns>
    public bool TryGetDouble(out double value)
    {
        return double.TryParse(RawValue, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    /// <summary>
    /// Gets the value as an <see cref="int"/>.
    /// <para>
    /// This parses <see cref="RawValue"/>.
    /// </para>
    /// </summary>
    /// <returns>The value as an <see cref="int"/>.</returns>
    /// <exception cref="HeroesStormDataException">Thrown when the value cannot be converted to an <see cref="int"/>, or is outside the range of an <see cref="int"/>.</exception>
    public int GetInt32()
    {
        try
        {
            return int.Parse(RawValue, NumberStyles.Integer, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (ex is FormatException or OverflowException)
        {
            throw new HeroesStormDataException($"Could not convert value '{RawValue}' to an int32.", ex);
        }
    }

    /// <summary>
    /// Tries to get the value as an <see cref="int"/>.
    /// <para>
    /// This parses <see cref="RawValue"/>; tokens are not replaced first.
    /// </para>
    /// </summary>
    /// <param name="value">When this method returns, contains the value as an <see cref="int"/> if the conversion succeeded, otherwise <c>0</c>.</param>
    /// <returns><see langword="true"/> if the value can be converted to an <see cref="int"/>, otherwise <see langword="false"/>.</returns>
    public bool TryGetInt32(out int value)
    {
        return int.TryParse(RawValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }

    /// <summary>
    /// Determines whether this instance is equal to another object.
    /// When <paramref name="obj"/> is a <see cref="string"/>, it is compared against <see cref="RawValue"/>, so a missing value equals <see cref="string.Empty"/>.
    /// When <paramref name="obj"/> is a <see cref="StormXmlValue"/>, the raw values are compared and a missing value is not equal to an empty one.
    /// Comparisons are ordinal and case-sensitive.
    /// </summary>
    /// <param name="obj">The object to compare with the current instance.</param>
    /// <returns><see langword="true"/> if equal; otherwise, <see langword="false"/>.</returns>
    public override bool Equals(object? obj)
    {
        if (obj is string str)
            return string.Equals(RawValue, str, StringComparison.Ordinal);

        if (obj is StormXmlValue other)
            return string.Equals(_rawValue, other._rawValue, StringComparison.Ordinal);

        return false;
    }

    /// <inheritdoc/>
    public override int GetHashCode() => RawValue.GetHashCode(StringComparison.Ordinal);

    /// <summary>
    /// Gets the value with tokens replaced. Same as <see cref="GetString"/>.
    /// </summary>
    /// <returns>The value with tokens replaced, or an empty string if there is no value.</returns>
    public override string ToString() => GetString();

    /// <summary>
    /// Gets the same value under another root member (a merged or cloned element), keeping the id that <c>##id##</c> was fixed to.
    /// </summary>
    /// <param name="rootMember">The root member of the new element.</param>
    /// <returns>The value under <paramref name="rootMember"/>.</returns>
    internal StormXmlValue WithRootMember(StormXmlMember rootMember) => new(_rawValue, rootMember, _fixedId);

    /// <summary>
    /// Gets the value with <c>##id##</c> fixed to <paramref name="id"/>, unless it is already fixed to an earlier element's id or has no token.
    /// </summary>
    /// <param name="id">The <c>id</c> of the non-default element a child inherits this value through.</param>
    /// <returns>The value with <c>##id##</c> fixed.</returns>
    internal StormXmlValue WithFixedId(string id)
    {
        if (_fixedId is not null || _rawValue is null || !_rawValue.Contains(StormXmlConstants.TokenDelimiter, StringComparison.Ordinal))
            return this;

        return new StormXmlValue(_rawValue, _rootMember, id);
    }

    // a token is a member of the root element that has a value, such as a <?token?> or the id attribute. A fixed id replaces the root's id
    private readonly struct RootMemberTokenValueLookup(StormXmlMember rootMember, string? fixedId) : IStormXmlTokenValueLookup
    {
        public bool TryGetValue(ReadOnlySpan<char> name, [NotNullWhen(true)] out string? value)
        {
            if (fixedId is not null && name.Equals(StormXmlConstants.IdAttributeName, StringComparison.Ordinal))
            {
                value = fixedId;
                return true;
            }

            if (rootMember.TryGetMember(name, out StormXmlArray? stormXmlArray) && stormXmlArray.Value.HasValue)
            {
                value = stormXmlArray.Value.RawValue;
                return true;
            }

            value = null;
            return false;
        }
    }
}
