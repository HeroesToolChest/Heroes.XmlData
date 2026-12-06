using System.Collections.Concurrent;

namespace Heroes.StormData.Cache.Elements;

/// <summary>
/// Caches merged <see cref="StormXmlElement"/>s by catalog name and <c>id</c>.
/// <para>
/// <see cref="GetOrMerge(ReadOnlySpan{char}, ReadOnlySpan{char})"/> can be called from more than one thread at the same time.
/// <see cref="Clear"/> must not be called at the same time as it, it is only called while the data is loaded or unloaded.
/// </para>
/// </summary>
internal sealed class MergedStormXmlElementCache
{
    private readonly StormXmlElementMerger _stormXmlElementMerger;

    // merged elements by catalog name, then by id (null when the element doesn't exist)
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, StormXmlElement?>.AlternateLookup<ReadOnlySpan<char>>> _mergedStormXmlElementsByIdByCatalog =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, StormXmlElement?>.AlternateLookup<ReadOnlySpan<char>>>.AlternateLookup<ReadOnlySpan<char>> _mergedStormXmlElementsByIdByCatalogLookup;

    /// <summary>
    /// Initializes a new instance of the <see cref="MergedStormXmlElementCache"/> class.
    /// </summary>
    /// <param name="stormXmlElementMerger">The merger that creates the elements that aren't cached yet.</param>
    public MergedStormXmlElementCache(StormXmlElementMerger stormXmlElementMerger)
    {
        _stormXmlElementMerger = stormXmlElementMerger;
        _mergedStormXmlElementsByIdByCatalogLookup = _mergedStormXmlElementsByIdByCatalog.GetAlternateLookup<ReadOnlySpan<char>>();
    }

    /// <summary>
    /// Gets the merged <see cref="StormXmlElement"/> by its <c>id</c> from the specified catalog name, merging and caching it if it isn't cached yet.
    /// <para>
    /// The same instance is returned on later calls, so it must not be modified.
    /// A cached element (or a cached not found) is kept when the data changes, until <see cref="Clear"/> is called.
    /// </para>
    /// <para>
    /// When more than one thread merges the same element at the same time, the first one cached is kept and returned to all of them.
    /// </para>
    /// </summary>
    /// <param name="id">The <c>id</c> of the <see cref="StormXmlElement"/>. This is case-sensitive.</param>
    /// <param name="catalogName">The catalog name of the <see cref="StormXmlElement"/>. This is case-insensitive.</param>
    /// <returns>The merged <see cref="StormXmlElement"/> if found; otherwise, <see langword="null"/>.</returns>
    public StormXmlElement? GetOrMerge(ReadOnlySpan<char> id, ReadOnlySpan<char> catalogName)
    {
        var mergedStormXmlElementsById = GetOrAddCatalog(catalogName);

        if (mergedStormXmlElementsById.TryGetValue(id, out StormXmlElement? mergedStormXmlElement))
            return mergedStormXmlElement;

        // merged outside of the dictionary, so a slow merge does not hold up the other lookups.
        // another thread can merge the same element at the same time, then the one that was added first is used, so the same instance is always returned
        mergedStormXmlElement = _stormXmlElementMerger.GetMerged(id, catalogName);

        if (!mergedStormXmlElementsById.TryAdd(id, mergedStormXmlElement))
            mergedStormXmlElementsById.TryGetValue(id, out mergedStormXmlElement);

        return mergedStormXmlElement;
    }

    /// <summary>
    /// Clears the cached merged elements.
    /// </summary>
    public void Clear()
    {
        _mergedStormXmlElementsByIdByCatalog.Clear();
    }

    // the merged elements of a catalog. If another thread adds the catalog at the same time, the one that was added first is used
    private ConcurrentDictionary<string, StormXmlElement?>.AlternateLookup<ReadOnlySpan<char>> GetOrAddCatalog(ReadOnlySpan<char> catalogName)
    {
        if (_mergedStormXmlElementsByIdByCatalogLookup.TryGetValue(catalogName, out var mergedStormXmlElementsById))
            return mergedStormXmlElementsById;

        // case-sensitive for ids
        mergedStormXmlElementsById = new ConcurrentDictionary<string, StormXmlElement?>(StringComparer.Ordinal).GetAlternateLookup<ReadOnlySpan<char>>();

        if (!_mergedStormXmlElementsByIdByCatalogLookup.TryAdd(catalogName, mergedStormXmlElementsById))
            _mergedStormXmlElementsByIdByCatalogLookup.TryGetValue(catalogName, out mergedStormXmlElementsById);

        return mergedStormXmlElementsById;
    }
}
