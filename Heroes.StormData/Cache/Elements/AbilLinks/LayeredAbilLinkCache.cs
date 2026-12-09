namespace Heroes.StormData.Cache.Elements.AbilLinks;

/// <summary>
/// Gets the ability link indexes across the base, map, and custom data storages.
/// <para>
/// The index of an ability link is its position in the order the game first sees it while loading the XML data, which is the base data, then the map data, and then the custom data.
/// The indexes start at <c>0</c>. The default element (the element with no <c>id</c>) of each ability class also takes an index.
/// </para>
/// <para>
/// The indexes are worked out by <see cref="Rebuild"/>, not when the <see cref="AbilLinkCache"/>s change, so they stay as they are until it is called.
/// </para>
/// </summary>
internal sealed class LayeredAbilLinkCache
{
    // the index of the first ability link
    private const int FirstIndex = 0;

    private readonly AbilLinkCache[] _abilLinkCaches;

    // the ids in index order, the first one is index 0. An index that has no id is an empty string
    private string[] _ids = [];
    private Dictionary<string, int>.AlternateLookup<ReadOnlySpan<char>> _indexById = new Dictionary<string, int>(StringComparer.Ordinal).GetAlternateLookup<ReadOnlySpan<char>>();

    // the number of ids from the base and map caches. The custom cache is last, so its ids are the ones after them
    private int _baseAndMapCount;

    public LayeredAbilLinkCache(AbilLinkCache baseAbilLinkCache, AbilLinkCache mapAbilLinkCache, AbilLinkCache customAbilLinkCache)
    {
        // in the order they are loaded, the custom cache must be last
        _abilLinkCaches = [baseAbilLinkCache, mapAbilLinkCache, customAbilLinkCache];
    }

    /// <summary>
    /// Gets the <c>id</c>s of the ability links in index order.
    /// </summary>
    /// <param name="includeCustom">
    /// Whether to include the ability links that only the custom data has. They are always the last indexes, so leaving them out does not change the index of any other.
    /// </param>
    /// <returns>
    /// A new list of the <c>id</c>s in index order. The first index is <c>0</c>, so the <c>id</c> of an index is at the same position.
    /// An index that has no <c>id</c> is an empty string.
    /// </returns>
    public List<string> GetAbilLinkIds(bool includeCustom = false)
    {
        return includeCustom ? [.. _ids] : [.. _ids.AsSpan(0, _baseAndMapCount)];
    }

    /// <summary>
    /// Tries to get the <c>id</c> of an ability link from its index.
    /// </summary>
    /// <param name="abilLink">The index of the ability link.</param>
    /// <param name="id">When this method returns, contains the <c>id</c>, if the index has one; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if the index has an <c>id</c>; otherwise, <see langword="false"/>.</returns>
    public bool TryGetAbilLinkId(int abilLink, [NotNullWhen(true)] out string? id)
    {
        // int.MinValue - FirstIndex would overflow
        if (abilLink >= FirstIndex && abilLink - FirstIndex < _ids.Length && _ids[abilLink - FirstIndex].Length > 0)
        {
            id = _ids[abilLink - FirstIndex];
            return true;
        }

        id = null;
        return false;
    }

    /// <summary>
    /// Tries to get the index of an ability link from its <c>id</c>.
    /// </summary>
    /// <param name="id">The <c>id</c> of the ability link. This is case-sensitive.</param>
    /// <param name="abilLink">When this method returns, contains the index, if found; otherwise, <c>0</c>.</param>
    /// <returns><see langword="true"/> if the <c>id</c> has an index; otherwise, <see langword="false"/>.</returns>
    public bool TryGetAbilLink(ReadOnlySpan<char> id, out int abilLink)
    {
        return _indexById.TryGetValue(id, out abilLink);
    }

    /// <summary>
    /// Works out the indexes again from the entries of the <see cref="AbilLinkCache"/>s, base, then map, then custom.
    /// Called after the entries of any of them change.
    /// </summary>
    public void Rebuild()
    {
        List<string> ids = [];
        Dictionary<string, int> indexById = new(StringComparer.Ordinal);
        HashSet<string> defaultElementNames = new(StringComparer.Ordinal);

        int baseAndMapCount = 0;

        for (int i = 0; i < _abilLinkCaches.Length; i++)
        {
            // the custom cache is the last one
            if (i == _abilLinkCaches.Length - 1)
                baseAndMapCount = ids.Count;

            foreach (AbilLinkEntry entry in _abilLinkCaches[i].Entries)
            {
                if (entry.IsDefaultElement)
                {
                    if (defaultElementNames.Add(entry.Value))
                        ids.Add(string.Empty);
                }
                else if (indexById.TryAdd(entry.Value, ids.Count + FirstIndex))
                {
                    ids.Add(entry.Value);
                }
            }
        }

        _ids = [.. ids];
        _baseAndMapCount = baseAndMapCount;
        _indexById = indexById.GetAlternateLookup<ReadOnlySpan<char>>();
    }
}
