namespace Heroes.StormData.Xml.Parsing;

/// <summary>
/// Replaces the tokens in a value (e.g. <c>##abil##</c>) with their values.
/// </summary>
/// <remarks>
/// <para>
/// A token starts at a <c>##</c> and ends at the next <c>##</c> after it. Its name is the text in between, with any extra <c>#</c> at either end removed
/// (e.g. <c>###abil##</c> is the token <c>abil</c>). A token that has no value, or no name (<c>####</c>), is kept as it is, and a <c>##</c> that has no closing <c>##</c> is kept as text.
/// </para>
/// <para>
/// The value of a token is not replaced again, so a value that has a token keeps it.
/// </para>
/// </remarks>
internal static class StormXmlTokenReplacer
{
    // the size of the stack buffer the replaced value is built in, a longer value rents a buffer instead
    private const int StackBufferLength = 256;

    /// <summary>
    /// Replaces the tokens in a value with their values in a dictionary.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="tokenValues">The values of the tokens by their name.</param>
    /// <returns>The value with its tokens replaced, or <paramref name="value"/> itself (the same instance) if no token was replaced.</returns>
    public static string Replace(string value, Dictionary<string, string> tokenValues)
    {
        int start = IndexOfDelimiter(value, 0);

        // the lookup is only made once there is a token
        if (start < 0)
            return value;

        return Replace(value, start, new DictionaryTokenValueLookup(tokenValues.GetAlternateLookup<ReadOnlySpan<char>>()));
    }

    /// <summary>
    /// Replaces the tokens in a value with their values from a lookup.
    /// </summary>
    /// <typeparam name="TLookup">The type of the lookup.</typeparam>
    /// <param name="value">The value.</param>
    /// <param name="lookup">The lookup that has the values of the tokens.</param>
    /// <returns>The value with its tokens replaced, or <paramref name="value"/> itself (the same instance) if no token was replaced.</returns>
    public static string Replace<TLookup>(string value, TLookup lookup)
        where TLookup : struct, IStormXmlTokenValueLookup
    {
        // most values have no token
        int start = IndexOfDelimiter(value, 0);

        if (start < 0)
            return value;

        return Replace(value, start, lookup);
    }

    // replaces the tokens from the first ## at 'start'
    private static string Replace<TLookup>(string value, int start, TLookup lookup)
        where TLookup : struct, IStormXmlTokenValueLookup
    {
        // nothing is built until a token has a value, so a value with no token to replace does not allocate
        while (start >= 0)
        {
            if (!TryGetToken(value, start, out int end, out ReadOnlySpan<char> name))
                return value;

            if (!name.IsEmpty && lookup.TryGetValue(name, out string? tokenValue))
                return ReplaceFrom(value, start, end, tokenValue, lookup);

            start = IndexOfDelimiter(value, end);
        }

        return value;
    }

    // replaces the tokens from the first one that has a value
    private static string ReplaceFrom<TLookup>(string value, int start, int end, string tokenValue, TLookup lookup)
        where TLookup : struct, IStormXmlTokenValueLookup
    {
        TokenStringBuilder builder = new(stackalloc char[StackBufferLength]);

        try
        {
            builder.Append(value.AsSpan(0, start));
            builder.Append(tokenValue);

            // the start of the text that is not copied yet
            int position = end;

            start = IndexOfDelimiter(value, end);

            while (start >= 0 && TryGetToken(value, start, out end, out ReadOnlySpan<char> name))
            {
                if (!name.IsEmpty && lookup.TryGetValue(name, out string? nextTokenValue))
                {
                    builder.Append(value.AsSpan(position, start - position));
                    builder.Append(nextTokenValue);

                    position = end;
                }

                start = IndexOfDelimiter(value, end);
            }

            builder.Append(value.AsSpan(position));

            return builder.Build();
        }
        finally
        {
            builder.Dispose();
        }
    }

    // the token that starts at the ## at 'start', which ends after the next ##
    private static bool TryGetToken(string value, int start, out int end, out ReadOnlySpan<char> name)
    {
        int closing = IndexOfDelimiter(value, start + StormXmlConstants.TokenDelimiter.Length);

        if (closing < 0)
        {
            end = value.Length;
            name = default;

            return false;
        }

        end = closing + StormXmlConstants.TokenDelimiter.Length;
        name = value.AsSpan(start, end - start).Trim('#');

        return true;
    }

    // the index of the next ##, searching for a single # is faster than searching for ##
    private static int IndexOfDelimiter(string value, int startIndex)
    {
        while (startIndex < value.Length)
        {
            int index = value.AsSpan(startIndex).IndexOf('#');

            if (index < 0)
                return -1;

            index += startIndex;

            if (index + 1 < value.Length && value[index + 1] == '#')
                return index;

            // the next character is not a #, so the next ## cannot start before the one after it
            startIndex = index + 2;
        }

        return -1;
    }

    private readonly struct DictionaryTokenValueLookup(Dictionary<string, string>.AlternateLookup<ReadOnlySpan<char>> tokenValues) : IStormXmlTokenValueLookup
    {
        public bool TryGetValue(ReadOnlySpan<char> name, [NotNullWhen(true)] out string? value) => tokenValues.TryGetValue(name, out value);
    }

    // builds a string in a caller-provided buffer, and rents a larger one if it does not fit
    private ref struct TokenStringBuilder
    {
        private char[]? _rentedBuffer;
        private Span<char> _buffer;
        private int _length;

        public TokenStringBuilder(Span<char> buffer)
        {
            _buffer = buffer;
        }

        public void Append(ReadOnlySpan<char> text)
        {
            if (_length + text.Length > _buffer.Length)
                Grow(text.Length);

            text.CopyTo(_buffer[_length..]);
            _length += text.Length;
        }

        public readonly string Build() => new(_buffer[.._length]);

        public void Dispose()
        {
            if (_rentedBuffer is not null)
            {
                ArrayPool<char>.Shared.Return(_rentedBuffer);
                _rentedBuffer = null;
            }
        }

        private void Grow(int additionalLength)
        {
            char[] largerBuffer = ArrayPool<char>.Shared.Rent(Math.Max(_buffer.Length * 2, _length + additionalLength));

            _buffer[.._length].CopyTo(largerBuffer);

            Dispose();

            _rentedBuffer = largerBuffer;
            _buffer = largerBuffer;
        }
    }
}
