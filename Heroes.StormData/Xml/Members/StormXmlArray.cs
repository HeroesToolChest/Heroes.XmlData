namespace Heroes.StormData.Xml.Members;

/// <summary>
/// Represents an array of members for an element. Can be indexed by name or by numerical index.
/// </summary>
public sealed class StormXmlArray
{
    // the properties in the array. A null is a removed item (removed="1"), so the items after it keep their indexes
    private readonly List<StormXmlMember?> _stormXmlMembers;

    // some members in the array can be indexed by name. Created on the first named index, as almost every array has none
    // and a merged element clones every array
    private Dictionary<string, int>? _indexByMemberName;

    // the indexes (numerical or named) of the removed="1" items, in the order of the XML. They are removed from the earlier definitions
    // this array is merged into, so they are not members of this array. Created on the first one, as almost every array has none
    private List<string>? _removedIndexes;

    // the positions of the array items that had no index attribute. When this array is merged into an earlier definition, these items are
    // added after its items rather than merged into the item at the same position. Created on the first one, as only an array has them
    private HashSet<int>? _unindexedPositions;

    internal StormXmlArray(bool isArray)
        : this(isArray, 0)
    {
    }

    // the capacity is the number of members a clone will have
    private StormXmlArray(bool isArray, int capacity)
    {
        IsArray = isArray;
        _stormXmlMembers = new List<StormXmlMember?>(capacity);
    }

    /// <summary>
    /// Gets the value of this member, or an empty value (<see cref="StormXmlValue.HasValue"/> is <see langword="false"/>) if there is none.
    /// <para>
    /// For an attribute, this is the attribute's value. For a single element, this is its <c>value</c> attribute. If the element appears more than once, the last one with a <c>value</c> attribute wins.
    /// An array has no value of its own; get each member's value through <see cref="ByIndex"/> instead.
    /// </para>
    /// </summary>
    public StormXmlValue Value { get; internal set; }

    /// <summary>
    /// Gets a value indicating whether this instance represents an array of members.
    /// </summary>
    public bool IsArray { get; }

    /// <summary>
    /// Gets a lookup for members by index.
    /// </summary>
    public IndexLookup ByIndex => new(this);

    /// <summary>
    /// Gets a lookup for members by name.
    /// This lookup is only valid when this instance represents a single member rather than an array.
    /// </summary>
    public MemberLookup ByMember => new(this);

    /// <summary>
    /// Gets the member with the specified name of the single underlying member.
    /// This lookup is only valid when this instance represents a single member rather than an array.
    /// </summary>
    /// <param name="name">The name of the member.</param>
    /// <returns>The member with the specified name.</returns>
    /// <exception cref="KeyNotFoundException">Thrown if this instance represents an array, or if the member was not found.</exception>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="name"/> is <see langword="null"/>.</exception>
    public StormXmlArray GetMember(string name)
    {
        if (TryGetMember(name, out StormXmlArray? member))
            return member;

        throw new KeyNotFoundException($"The member '{name}' was not found.");
    }

    /// <summary>
    /// Gets the member with the specified name of the single underlying member.
    /// This lookup is only valid when this instance represents a single member rather than an array.
    /// </summary>
    /// <param name="name">The name of the member.</param>
    /// <returns>The member with the specified name.</returns>
    /// <exception cref="KeyNotFoundException">Thrown if this instance represents an array, or if the member was not found.</exception>
    public StormXmlArray GetMember(ReadOnlySpan<char> name)
    {
        if (TryGetMember(name, out StormXmlArray? member))
            return member;

        throw new KeyNotFoundException($"The member '{name}' was not found.");
    }

    /// <summary>
    /// Tries to get the member with the specified name of the single underlying member.
    /// This lookup is only valid when this instance represents a single member rather than an array.
    /// </summary>
    /// <param name="name">The name of the member.</param>
    /// <param name="member">When this method returns, contains the member with the specified name, if found; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if the member was found; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="name"/> is <see langword="null"/>.</exception>
    public bool TryGetMember(string name, [NotNullWhen(true)] out StormXmlArray? member)
    {
        ArgumentNullException.ThrowIfNull(name);

        return TryGetMember(name.AsSpan(), out member);
    }

    /// <summary>
    /// Tries to get the member with the specified name of the single underlying member.
    /// This lookup is only valid when this instance represents a single member rather than an array.
    /// </summary>
    /// <param name="name">The name of the member.</param>
    /// <param name="member">When this method returns, contains the member with the specified name, if found; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if the member was found; otherwise, <see langword="false"/>.</returns>
    public bool TryGetMember(ReadOnlySpan<char> name, [NotNullWhen(true)] out StormXmlArray? member)
    {
        // a single entry made from an attribute has a value but no members
        if (!IsArray && _stormXmlMembers.Count > 0 && _stormXmlMembers[0] is StormXmlMember singleMember)
        {
            if (singleMember.TryGetMember(name, out member))
            {
                return true;
            }
        }

        member = null;
        return false;
    }

    /// <summary>
    /// Gets the member at the specified index by numerical index.
    /// </summary>
    /// <param name="index">The numerical index of the member.</param>
    /// <returns>The member at the specified index.</returns>
    /// <exception cref="KeyNotFoundException">Thrown if this instance does not represent an array, or if the index was not found.</exception>
    public StormXmlMember GetByIndex(int index)
    {
        if (TryGetByIndex(index, out StormXmlMember? member))
            return member;

        throw new KeyNotFoundException($"The index '{index}' was not found.");
    }

    /// <summary>
    /// Gets the member at the specified index by name.
    /// </summary>
    /// <param name="name">The name of the index.</param>
    /// <returns>The member at the specified index.</returns>
    /// <exception cref="KeyNotFoundException">Thrown if this instance does not represent an array, or if the index was not found.</exception>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="name"/> is <see langword="null"/>.</exception>
    public StormXmlMember GetByIndex(string name)
    {
        if (TryGetByIndex(name, out StormXmlMember? member))
            return member;

        throw new KeyNotFoundException($"The index '{name}' was not found.");
    }

    /// <summary>
    /// Gets the member at the specified index by name.
    /// </summary>
    /// <param name="name">The name of the index.</param>
    /// <returns>The member at the specified index.</returns>
    /// <exception cref="KeyNotFoundException">Thrown if this instance does not represent an array, or if the index was not found.</exception>
    public StormXmlMember GetByIndex(ReadOnlySpan<char> name)
    {
        if (TryGetByIndex(name, out StormXmlMember? member))
            return member;

        throw new KeyNotFoundException($"The index '{name}' was not found.");
    }

    /// <summary>
    /// Tries to get the member at the specified index by numerical index.
    /// </summary>
    /// <param name="index">The numerical index of the member.</param>
    /// <param name="member">When this method returns, contains the member at the specified index, if found; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if the member was found; otherwise, <see langword="false"/>.</returns>
    public bool TryGetByIndex(int index, [NotNullWhen(true)] out StormXmlMember? member)
    {
        if (IsArray)
        {
            if (index >= 0 && index < _stormXmlMembers.Count)
            {
                member = _stormXmlMembers[index];
                return member is not null;
            }
        }

        member = null;
        return false;
    }

    /// <summary>
    /// Tries to get the member at the specified index by name.
    /// </summary>
    /// <param name="name">The name of the index.</param>
    /// <param name="member">When this method returns, contains the member at the specified index, if found; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if the member was found; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="name"/> is <see langword="null"/>.</exception>
    public bool TryGetByIndex(string name, [NotNullWhen(true)] out StormXmlMember? member)
    {
        ArgumentNullException.ThrowIfNull(name);

        return TryGetByIndex(name.AsSpan(), out member);
    }

    /// <summary>
    /// Tries to get the member at the specified index by name.
    /// </summary>
    /// <param name="name">The name of the index.</param>
    /// <param name="member">When this method returns, contains the member at the specified index, if found; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if the member was found; otherwise, <see langword="false"/>.</returns>
    public bool TryGetByIndex(ReadOnlySpan<char> name, [NotNullWhen(true)] out StormXmlMember? member)
    {
        if (IsArray)
        {
            if (int.TryParse(name, out int numericalIndex))
            {
                if (numericalIndex >= 0 && numericalIndex < _stormXmlMembers.Count)
                {
                    member = _stormXmlMembers[numericalIndex];
                    return member is not null;
                }
            }
            else if (_indexByMemberName is not null && _indexByMemberName.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(name, out int index))
            {
                member = _stormXmlMembers[index];
                return member is not null;
            }
        }

        member = null;
        return false;
    }

    /// <summary>
    /// Determines whether the specified numerical index exists in the array.
    /// </summary>
    /// <param name="index">The numerical index of the member.</param>
    /// <returns><see langword="true"/> if the index exists; otherwise, <see langword="false"/>.</returns>
    public bool ContainsIndex(int index)
    {
        if (!IsArray)
            return false;

        return index >= 0 && index < _stormXmlMembers.Count && _stormXmlMembers[index] is not null;
    }

    /// <summary>
    /// Determines whether the specified index exists in the array.
    /// </summary>
    /// <param name="name">The name of the index.</param>
    /// <returns><see langword="true"/> if the index exists; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="name"/> is <see langword="null"/>.</exception>
    public bool ContainsIndex(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        return ContainsIndex(name.AsSpan());
    }

    /// <summary>
    /// Determines whether the specified index exists in the array.
    /// </summary>
    /// <param name="name">The name of the index.</param>
    /// <returns><see langword="true"/> if the index exists; otherwise, <see langword="false"/>.</returns>
    public bool ContainsIndex(ReadOnlySpan<char> name)
    {
        if (!IsArray)
            return false;

        if (int.TryParse(name, out int numericalIndex))
        {
            return numericalIndex >= 0 && numericalIndex < _stormXmlMembers.Count && _stormXmlMembers[numericalIndex] is not null;
        }

        return _indexByMemberName is not null && _indexByMemberName.GetAlternateLookup<ReadOnlySpan<char>>().ContainsKey(name);
    }

    /// <summary>
    /// Gets all the indexes of the array in positional order. A named index is returned as its name; otherwise, the numerical index is returned as a string.
    /// Each returned index can be passed to <see cref="ByIndex"/> or <see cref="GetByIndex(string)"/>.
    /// <para>
    /// An item removed by a later definition (<c>removed="1"</c>) is left out, and the items after it keep their indexes, so the numerical indexes can have gaps.
    /// </para>
    /// </summary>
    /// <returns>The indexes of the array, or an empty list if this instance does not represent an array.</returns>
    public IReadOnlyList<string> GetIndexes()
    {
        if (!IsArray || _stormXmlMembers.Count < 1)
            return [];

        string?[] namedIndexesByPosition = new string?[_stormXmlMembers.Count];

        if (_indexByMemberName is not null)
        {
            foreach ((string namedIndex, int position) in _indexByMemberName)
                namedIndexesByPosition[position] = namedIndex;
        }

        List<string> indexes = new(_stormXmlMembers.Count);

        for (int i = 0; i < _stormXmlMembers.Count; i++)
        {
            if (_stormXmlMembers[i] is null)
                continue;

            indexes.Add(namedIndexesByPosition[i] ?? i.ToString(CultureInfo.InvariantCulture));
        }

        return indexes;
    }

    internal void SetValue(string value, StormXmlMember rootMember)
    {
        Value = new StormXmlValue(value, rootMember);
    }

    internal void AddMember(StormXmlMember member, StormXmlMember rootMember)
    {
        // a single entry only holds one member, so a repeated element merges over the earlier one
        if (!IsArray && _stormXmlMembers.Count > 0 && _stormXmlMembers[0] is StormXmlMember singleMember)
            singleMember.Merge(member, rootMember);
        else if (!IsArray && _stormXmlMembers.Count > 0)
            _stormXmlMembers[0] = member;
        else if (IsArray)
            AppendMember(member);
        else
            _stormXmlMembers.Add(member);
    }

    internal void SetMemberByIndex(int index, StormXmlMember member)
    {
        while (_stormXmlMembers.Count < index)
        {
            _stormXmlMembers.Add(new StormXmlMember(member.Name));
        }

        if (_stormXmlMembers.Count == index)
        {
            _stormXmlMembers.Add(member);
        }
        else
        {
            _stormXmlMembers[index] = member;

            // the item is replaced by one set by its index
            _unindexedPositions?.Remove(index);
        }

        UpdateSingleValue(index, member);
    }

    internal void SetMemberByNamedIndex(string name, StormXmlMember member)
    {
        _indexByMemberName ??= new Dictionary<string, int>(StringComparer.Ordinal);

        if (_indexByMemberName.TryGetValue(name, out int i))
        {
            _stormXmlMembers[i] = member;
        }
        else
        {
            _indexByMemberName[name] = _stormXmlMembers.Count;
            _stormXmlMembers.Add(member);
        }
    }

    internal void AddRemovedIndex(string index)
    {
        (_removedIndexes ??= []).Add(index);
    }

    internal void Merge(StormXmlArray other, StormXmlMember rootMember)
    {
        if (ReferenceEquals(this, other))
            return;

        if (other.Value.HasValue)
            Value = other.Value.WithRootMember(rootMember);

        if (other._stormXmlMembers.Count > 0)
            MergeMembers(other, rootMember);

        if (other._removedIndexes is not null)
            RemoveIndexes(other._removedIndexes);
    }

    internal StormXmlArray Clone(StormXmlMember rootMember)
    {
        StormXmlArray clone = new(IsArray, _stormXmlMembers.Count);

        if (Value.HasValue)
            clone.Value = Value.WithRootMember(rootMember);

        if (_indexByMemberName is not null)
            clone._indexByMemberName = new Dictionary<string, int>(_indexByMemberName, StringComparer.Ordinal);

        if (_removedIndexes is not null)
            clone._removedIndexes = [.. _removedIndexes];

        if (_unindexedPositions is not null)
            clone._unindexedPositions = [.. _unindexedPositions];

        foreach (StormXmlMember? stormXmlMember in _stormXmlMembers)
            clone._stormXmlMembers.Add(stormXmlMember?.Clone(rootMember));

        return clone;
    }

    // fixes ##id## to the id of the non-default element a child inherits the values through
    internal void FixIdTokens(string id)
    {
        if (Value.HasValue)
            Value = Value.WithFixedId(id);

        foreach (StormXmlMember? stormXmlMember in _stormXmlMembers)
            stormXmlMember?.FixIdTokens(id);
    }

    private void MergeMembers(StormXmlArray other, StormXmlMember rootMember)
    {
        // the named indexes are stored as name -> position, so invert them to resolve a position back to its name
        Dictionary<int, string>? namedIndexesByPosition = null;

        if (other._indexByMemberName is not null && other._indexByMemberName.Count > 0)
        {
#if NET11_0_OR_GREATER
            namedIndexesByPosition = [with(other._indexByMemberName.Count)];
#else
            namedIndexesByPosition = new Dictionary<int, string>(other._indexByMemberName.Count);
#endif
            foreach ((string namedIndex, int position) in other._indexByMemberName)
            {
                namedIndexesByPosition[position] = namedIndex;
            }
        }

        for (int i = 0; i < other._stormXmlMembers.Count; i++)
        {
            // a removed item does not override the item at its index
            if (other._stormXmlMembers[i] is not StormXmlMember otherMember)
                continue;

            if (namedIndexesByPosition is not null && namedIndexesByPosition.TryGetValue(i, out string? namedIndex))
                MergeMemberByNamedIndex(namedIndex, otherMember, rootMember);
            else if (IsArray && other._unindexedPositions is not null && other._unindexedPositions.Contains(i))
                AppendMember(otherMember.Clone(rootMember)); // an item with no index is added after the earlier items, not merged into the one at its position
            else
                MergeMemberByIndex(i, otherMember, rootMember);
        }
    }

    // stays an item with no index, so it is also added after the items of the definitions this array is merged into later
    private void AppendMember(StormXmlMember member)
    {
        (_unindexedPositions ??= []).Add(_stormXmlMembers.Count);
        _stormXmlMembers.Add(member);
    }

    // a removed item leaves a gap (a null), so the items after it keep their indexes
    private void RemoveIndexes(List<string> removedIndexes)
    {
        foreach (string removedIndex in removedIndexes)
        {
            if (int.TryParse(removedIndex, out int numericalIndex))
            {
                if (numericalIndex >= 0 && numericalIndex < _stormXmlMembers.Count)
                {
                    _stormXmlMembers[numericalIndex] = null;
                    _unindexedPositions?.Remove(numericalIndex);
                }
            }
            else if (_indexByMemberName is not null && _indexByMemberName.Remove(removedIndex, out int position))
            {
                _stormXmlMembers[position] = null;
            }
        }

        // the gaps at the end are not followed by an item, so they are dropped
        int count = _stormXmlMembers.Count;

        while (count > 0 && _stormXmlMembers[count - 1] is null)
            count--;

        _stormXmlMembers.RemoveRange(count, _stormXmlMembers.Count - count);
    }

    private void MergeMemberByIndex(int index, StormXmlMember otherMember, StormXmlMember rootMember)
    {
        if (index < _stormXmlMembers.Count && _stormXmlMembers[index] is StormXmlMember existingMember)
        {
            existingMember.Merge(otherMember, rootMember);

            if (otherMember.Value.HasValue)
                UpdateSingleValue(index, existingMember);
        }
        else
        {
            SetMemberByIndex(index, otherMember.Clone(rootMember));
        }
    }

    // a single member's value is the value of its only item, so an item set by index="0" (e.g. <CastIntroTime index="0" value="4.5"/>
    // over an earlier <CastIntroTime value="6"/>) also changes the value
    private void UpdateSingleValue(int index, StormXmlMember member)
    {
        if (!IsArray && index == 0 && member.Value.HasValue)
            Value = member.Value;
    }

    private void MergeMemberByNamedIndex(string namedIndex, StormXmlMember otherMember, StormXmlMember rootMember)
    {
        if (_indexByMemberName is not null && _indexByMemberName.TryGetValue(namedIndex, out int index) && _stormXmlMembers[index] is StormXmlMember existingMember)
            existingMember.Merge(otherMember, rootMember);
        else
            SetMemberByNamedIndex(namedIndex, otherMember.Clone(rootMember));
    }

    /// <summary>
    /// Provides a lookup for members by index.
    /// </summary>
    /// <param name="owner">The <see cref="StormXmlArray"/> instance that owns the members.</param>
    public readonly struct IndexLookup(StormXmlArray owner)
    {
        /// <summary>
        /// Gets the member at the specified index by name.
        /// </summary>
        /// <param name="name">The name of the index.</param>
        /// <returns>The member at the specified index.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="name"/> is <see langword="null"/>.</exception>
        public StormXmlMember this[string name] => owner.GetByIndex(name);

        /// <summary>
        /// Gets the member at the specified index by name.
        /// </summary>
        /// <param name="name">The name of the index.</param>
        /// <returns>The member at the specified index.</returns>
        public StormXmlMember this[ReadOnlySpan<char> name] => owner.GetByIndex(name);

        /// <summary>
        /// Gets the member at the specified index by numerical index.
        /// </summary>
        /// <param name="index">The numerical index of the member.</param>
        /// <returns>The member at the specified index.</returns>
        public StormXmlMember this[int index] => owner.GetByIndex(index);
    }

    /// <summary>
    /// Provides a lookup for members by name.
    /// </summary>
    /// <param name="owner">The <see cref="StormXmlArray"/> instance that owns the members.</param>
    public readonly struct MemberLookup(StormXmlArray owner)
    {
        /// <summary>
        /// Gets the member with the specified name of the single underlying element.
        /// This lookup is only valid when this instance represents a single member rather than an array.
        /// </summary>
        /// <param name="name">The name of the member.</param>
        /// <returns>The member with the specified name.</returns>
        public StormXmlArray this[string name] => owner.GetMember(name);

        /// <summary>
        /// Gets the member with the specified name of the single underlying element.
        /// This lookup is only valid when this instance represents a single member rather than an array.
        /// </summary>
        /// <param name="name">The name of the member.</param>
        /// <returns>The member with the specified name.</returns>
        public StormXmlArray this[ReadOnlySpan<char> name] => owner.GetMember(name);
    }
}
