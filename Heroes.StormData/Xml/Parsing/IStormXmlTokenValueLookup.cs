namespace Heroes.StormData.Xml.Parsing;

/// <summary>
/// Gets the value of a token by its name, for <see cref="StormXmlTokenReplacer"/>.
/// </summary>
/// <remarks>
/// Implement this on a <see langword="struct"/>, so <see cref="StormXmlTokenReplacer.Replace{TLookup}(string, TLookup)"/> is compiled for it and the lookup is not boxed.
/// </remarks>
internal interface IStormXmlTokenValueLookup
{
    /// <summary>
    /// Tries to get the value of a token.
    /// </summary>
    /// <param name="name">The name of the token, without the <c>##</c> delimiters (e.g. <c>abil</c> for <c>##abil##</c>).</param>
    /// <param name="value">When this method returns, contains the value of the token, if it has one; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if the token has a value; otherwise, <see langword="false"/>.</returns>
    bool TryGetValue(ReadOnlySpan<char> name, [NotNullWhen(true)] out string? value);
}
