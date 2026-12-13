namespace Heroes.StormData.DepotCache;

internal interface IDepotCache
{
    /// <summary>
    /// Gets the map data found in the <c>depotcache</c> directory. This is empty until <see cref="LoadDepotCache"/> is called.
    /// </summary>
    DepotCacheData Data { get; }

    /// <summary>
    /// Finds and loads the <c>.s2mv</c> and <c>.s2ma</c> files in the <c>depotcache</c> directory.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel loading. It is checked between files, and it also cancels the downloads of an online storage.</param>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled. The maps found before the cancel stay in <see cref="Data"/>.</exception>
    void LoadDepotCache(CancellationToken cancellationToken = default);
}
