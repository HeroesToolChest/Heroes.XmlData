namespace Heroes.StormData.DepotCache;

/// <summary>
/// A depot cache with no maps, for a source that has no depot cache.
/// </summary>
internal sealed class EmptyDepotCache : IDepotCache
{
    /// <inheritdoc/>
    public DepotCacheData Data { get; } = new();

    /// <inheritdoc/>
    public void LoadDepotCache(CancellationToken cancellationToken = default)
    {
    }
}
