using System.Runtime.InteropServices;

namespace Heroes.StormData.Xml.Members;

/// <summary>
/// Represents a member, that is either an element or attribute, for an XML element.
/// </summary>
public sealed class StormXmlMember
{
    private readonly Dictionary<string, StormXmlArray>.AlternateLookup<ReadOnlySpan<char>> _membersByName;

    // created on the first token, as almost every member has none and a merged element clones every member
    private Dictionary<string, StormXmlToken>? _tokens;

    internal StormXmlMember(string name)
        : this(name, 0)
    {
    }

    // the capacity is the number of members a clone will have
    private StormXmlMember(string name, int capacity)
    {
        Name = name;
        _membersByName = new Dictionary<string, StormXmlArray>(capacity, StringComparer.Ordinal).GetAlternateLookup<ReadOnlySpan<char>>();
    }

    /// <summary>
    /// Gets the name of the member. Can either be the element or attribute name.
    /// </summary>
    public string Name { get; private set; }

    /// <summary>
    /// Gets the value of the member's <c>value</c> attribute, or an empty value (<see cref="StormXmlValue.HasValue"/> is <see langword="false"/>) if it has none.
    /// </summary>
    public StormXmlValue Value { get; private set; }

    /// <summary>
    /// Gets the number of unique members the member has (elements that are arrays are counted as one single item).
    /// </summary>
    public int Count => _membersByName.Dictionary.Count;

    /// <summary>
    /// Gets or sets a value indicating whether the member is an item of an array (e.g. <c>&lt;Flags index="Continuous" value="1" /&gt;</c>), rather than a single member.
    /// <para>
    /// This is set when the element name ends with <c>Array</c>, is a known array element, or has an <c>index</c> attribute.
    /// The first occurrence of a member name decides whether its parent's <see cref="StormXmlArray"/> is an array (<see cref="StormXmlArray.IsArray"/>).
    /// </para>
    /// </summary>
    internal bool IsArrayItem { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the member has a <c>removed="1"</c> attribute (e.g. <c>&lt;LayoutButtons index="16" removed="1" /&gt;</c>).
    /// <para>
    /// Such a member with an <c>index</c> attribute is not added to its parent's <see cref="StormXmlArray"/>. Instead, its index is removed from the earlier definitions the array is merged into.
    /// </para>
    /// </summary>
    internal bool IsRemoved { get; set; }

    /// <summary>
    /// Gets the member with the specified name.
    /// </summary>
    /// <param name="name">The name of the member to get. The name is case-sensitive.</param>
    /// <returns>The member with the specified name.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="name"/> is <see langword="null"/>.</exception>
    public StormXmlArray this[string name] => GetMember(name);

    /// <summary>
    /// Gets the member with the specified name.
    /// </summary>
    /// <param name="name">The name of the member to get. The name is case-sensitive.</param>
    /// <returns>The member with the specified name.</returns>
    public StormXmlArray this[ReadOnlySpan<char> name] => GetMember(name);

    /// <summary>
    /// Gets the member with the specified name.
    /// </summary>
    /// <param name="name">The name of the member to get. The name is case-sensitive.</param>
    /// <returns>The member with the specified name.</returns>
    /// <exception cref="KeyNotFoundException">Thrown if the member with the specified name does not exist.</exception>
    public StormXmlArray GetMember(string name)
    {
        if (TryGetMember(name, out StormXmlArray? property))
            return property;

        throw new KeyNotFoundException($"The member '{name}' was not found.");
    }

    /// <summary>
    /// Gets the member with the specified name.
    /// </summary>
    /// <param name="name">The name of the member to get. The name is case-sensitive.</param>
    /// <returns>The member with the specified name.</returns>
    /// <exception cref="KeyNotFoundException">Thrown if the member with the specified name does not exist.</exception>
    public StormXmlArray GetMember(ReadOnlySpan<char> name)
    {
        if (TryGetMember(name, out StormXmlArray? property))
            return property;

        throw new KeyNotFoundException($"The member '{name}' was not found.");
    }

    /// <summary>
    /// Tries to get the member with the specified name, returning a value indicating whether the member exists.
    /// </summary>
    /// <param name="name">The name of the member to get. The name is case-sensitive.</param>
    /// <param name="property">When this method returns, contains the member with the specified name, if it exists; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if the member with the specified name exists; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="name"/> is <see langword="null"/>.</exception>
    public bool TryGetMember(string name, [NotNullWhen(true)] out StormXmlArray? property)
    {
        return _membersByName.Dictionary.TryGetValue(name, out property);
    }

    /// <summary>
    /// Tries to get the member with the specified name, returning a value indicating whether the member exists.
    /// </summary>
    /// <param name="name">The name of the member to get. The name is case-sensitive.</param>
    /// <param name="property">When this method returns, contains the member with the specified name, if it exists; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if the member with the specified name exists; otherwise, <see langword="false"/>.</returns>
    public bool TryGetMember(ReadOnlySpan<char> name, [NotNullWhen(true)] out StormXmlArray? property)
    {
        return _membersByName.TryGetValue(name, out property);
    }

    /// <summary>
    /// Determines whether the member with the specified name exists.
    /// </summary>
    /// <param name="name">The name of the member to check. The name is case-sensitive.</param>
    /// <returns><see langword="true"/> if the member with the specified name exists; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="name"/> is <see langword="null"/>.</exception>
    public bool ContainsMember(string name)
    {
        return _membersByName.Dictionary.ContainsKey(name);
    }

    /// <summary>
    /// Determines whether the member with the specified name exists.
    /// </summary>
    /// <param name="name">The name of the member to check. The name is case-sensitive.</param>
    /// <returns><see langword="true"/> if the member with the specified name exists; otherwise, <see langword="false"/>.</returns>
    public bool ContainsMember(ReadOnlySpan<char> name)
    {
        return _membersByName.ContainsKey(name);
    }

    /// <summary>
    /// Adds a member to the current member, optionally specifying an index for array members.
    /// </summary>
    /// <param name="member">The member to add.</param>
    /// <param name="index">The index of the member if it is part of an array; can be a numerical index or a named index.</param>
    /// <param name="rootMember">The root member of the XML hierarchy, used when a repeated non-array member is merged over the earlier one. Defaults to this member.</param>
    internal void Add(StormXmlMember member, string? index = null, StormXmlMember? rootMember = null)
    {
        ref StormXmlArray? currentArray = ref CollectionsMarshal.GetValueRefOrAddDefault(_membersByName.Dictionary, member.Name, out bool arrayExists);

        if (!arrayExists || currentArray is null)
        {
            currentArray = new StormXmlArray(member.IsArrayItem);
        }

        // only an indexed member can be removed, as the index is what is removed
        if (member.IsRemoved && index is not null)
        {
            currentArray.AddRemovedIndex(index);
            return;
        }

        if (!member.IsArrayItem && member.TryGetMember(StormXmlConstants.ValueAttributeName, out StormXmlArray? valueProperty))
        {
            currentArray.Value = valueProperty.Value;
        }

        if (index is null)
            currentArray.AddMember(member, rootMember ?? this);
        else if (int.TryParse(index, out int numericalIndex))
            currentArray.SetMemberByIndex(numericalIndex, member);
        else
            currentArray.SetMemberByNamedIndex(index, member);
    }

    /// <summary>
    /// Adds a member value to the current member.
    /// </summary>
    /// <param name="name">The name of the member to add.</param>
    /// <param name="value">The value of the member to add.</param>
    /// <param name="rootMember">The root member of the XML hierarchy.</param>
    internal void Add(string name, string value, StormXmlMember rootMember)
    {
        ref StormXmlArray? currentArray = ref CollectionsMarshal.GetValueRefOrAddDefault(_membersByName.Dictionary, name, out bool arrayExists);

        if (!arrayExists || currentArray is null)
        {
            currentArray = new StormXmlArray(false);
        }

        currentArray.SetValue(value, rootMember);

        if (name.Equals(StormXmlConstants.ValueAttributeName, StringComparison.Ordinal))
        {
            Value = currentArray.Value;
        }
    }

    internal void AddToken(StormXmlToken token)
    {
        if (StormXmlConstants.ReservedTokenIds.Contains(token.Id))
            return;

        (_tokens ??= new(StringComparer.Ordinal))[token.Id] = token;

        Add(token.Id, token.Value, this);
    }

    internal void Merge(StormXmlMember other, StormXmlMember? rootMember = null)
    {
        if (ReferenceEquals(this, other))
            return;

        rootMember ??= this;

        if (other.Value.HasValue)
            Value = other.Value.WithRootMember(rootMember);

        Name = other.Name;

        foreach ((string name, StormXmlArray otherArray) in other._membersByName.Dictionary)
        {
            ref StormXmlArray? currentArray = ref CollectionsMarshal.GetValueRefOrAddDefault(_membersByName.Dictionary, name, out bool arrayExists);

            if (!arrayExists || currentArray is null)
                currentArray = otherArray.Clone(rootMember);
            else
                currentArray.Merge(otherArray, rootMember);
        }

        if (other._tokens is not null)
        {
            _tokens ??= new(StringComparer.Ordinal);

            foreach ((string id, StormXmlToken token) in other._tokens)
            {
                _tokens[id] = token;
            }
        }
    }

    internal StormXmlMember Clone(StormXmlMember? rootMember = null)
    {
        StormXmlMember clone = new(Name, _membersByName.Dictionary.Count)
        {
            IsArrayItem = IsArrayItem,
        };

        rootMember ??= clone;

        foreach ((string name, StormXmlArray stormXmlArray) in _membersByName.Dictionary)
            clone._membersByName.Dictionary[name] = stormXmlArray.Clone(rootMember);

        if (Value.HasValue)
            clone.Value = Value.WithRootMember(rootMember);

        if (_tokens is not null)
            clone._tokens = new Dictionary<string, StormXmlToken>(_tokens, StringComparer.Ordinal);

        return clone;
    }

    /// <summary>
    /// Fixes <c>##id##</c> in every value of this member and its members to <paramref name="id"/>, except in the values already fixed to an earlier element's id.
    /// <para>
    /// This is called on a non-default element before a child is merged into it, so the values the child inherits keep the <c>id</c> of the element they were set up in,
    /// while the child's own values use the child's <c>id</c>.
    /// </para>
    /// </summary>
    /// <param name="id">The <c>id</c> of the non-default element.</param>
    internal void FixIdTokens(string id)
    {
        if (Value.HasValue)
            Value = Value.WithFixedId(id);

        foreach (StormXmlArray stormXmlArray in _membersByName.Dictionary.Values)
            stormXmlArray.FixIdTokens(id);
    }

    /// <summary>
    /// Removes the member with the specified name, if it exists.
    /// </summary>
    /// <param name="name">The name of the member to remove.</param>
    /// <returns><see langword="true"/> if the member was removed; otherwise, <see langword="false"/>.</returns>
    internal bool Remove(string name)
    {
        bool removed = _membersByName.Dictionary.Remove(name);

        if (removed && name.Equals(StormXmlConstants.ValueAttributeName, StringComparison.Ordinal))
            Value = default;

        return removed;
    }
}
