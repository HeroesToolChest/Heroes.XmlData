namespace Heroes.StormData.Source;

internal abstract class HeroesSourceBase : IHeroesSource
{
    private readonly List<IStormMod> _stormMods = [];
    private readonly List<IStormMod> _stormMapMods = [];
    private readonly List<IStormMod> _stormCustomMods = [];

    // the maps of the custom stormmods, a later one replaces an earlier one with the same title
    private readonly Dictionary<string, S2MAProperties> _customS2MAPropertiesByTitle = new(StringComparer.OrdinalIgnoreCase);

    private IDepotCache? _depotCache;

    public HeroesSourceBase(string modsDirectoryPath, IStormModFactory stormModFactory)
        : this(modsDirectoryPath, stormModFactory, true)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="HeroesSourceBase"/> class.
    /// </summary>
    /// <param name="modsDirectoryPath">The full path to the <c>mods</c> directory.</param>
    /// <param name="stormModFactory">The factory that creates the <c>stormmods</c>.</param>
    /// <param name="hasBaseStormMods">
    /// <see langword="true"/> to add the base <c>stormmods</c> (<c>core</c>, <c>heroes</c>, and <c>heroesdata</c>), which are loaded by <see cref="LoadStormMods"/>;
    /// <see langword="false"/> for a source that has none.
    /// </param>
    protected HeroesSourceBase(string modsDirectoryPath, IStormModFactory stormModFactory, bool hasBaseStormMods)
    {
        ModsDirectoryPath = modsDirectoryPath;
        StormModFactory = stormModFactory;

        if (hasBaseStormMods)
            AddStormMods();
    }

    public string ModsDirectoryPath { get; }

    public SourceContainer SourceContainer { get; } = new();

    public IStormModFactory StormModFactory { get; }

    public IReadOnlyList<IStormMod> StormMapMods => _stormMapMods;

    public IReadOnlyList<IStormMod> StormCustomMods => _stormCustomMods;

    public void LoadStormMods(CancellationToken cancellationToken = default)
    {
        try
        {
            foreach (IStormMod stormMod in _stormMods)
            {
                SourceContainer.AddModContainer(stormMod.ModContainer);

                stormMod.LoadStormFiles(cancellationToken);
            }
        }
        finally
        {
            // also after a failure, so the caches match what was loaded
            SourceContainer.LayeredDataStorage.RefreshCaches();
        }
    }

    public void LoadDepotCache(CancellationToken cancellationToken = default)
    {
        _depotCache ??= CreateDepotCache();
        _depotCache.LoadDepotCache(cancellationToken);
    }

    public void LoadGameStrings(StormLocale stormLocale, CancellationToken cancellationToken = default)
    {
        SourceContainer.ClearGameStrings();

        try
        {
            foreach (IStormMod stormMod in _stormMods)
                stormMod.LoadStormGameStrings(stormLocale, cancellationToken);

            foreach (IStormMod stormMod in _stormMapMods)
                stormMod.LoadStormGameStrings(stormLocale, cancellationToken);

            foreach (IStormMod stormMod in _stormCustomMods)
                stormMod.LoadStormGameStrings(stormLocale, cancellationToken);
        }
        catch
        {
            // the gamestrings that were loaded before the failure are only part of the locale, so none are kept
            SourceContainer.ClearGameStrings();
            throw;
        }
    }

    public bool LoadStormMapMod(string mapTitle, CancellationToken cancellationToken = default)
    {
        if (!TryGetS2MAProperties(mapTitle, out S2MAProperties? s2maProperties))
            return false;

        UnloadStormMapMod();

        IStormMod mapRootMod = GetMpqStormMod(mapTitle, Path.Join(ModsDirectoryPath, s2maProperties.DirectoryPath), StormModType.Map);

        StormMapModResolver stormMapModResolver = new(localFile => GetStormMod(Path.Join(ModsDirectoryPath, localFile), StormModType.Map));

        _stormMapMods.AddRange(stormMapModResolver.Resolve(mapRootMod, s2maProperties.MapDependencies));

        try
        {
            // the resolver returns them in load order, dependencies first and the map root last
            foreach (IStormMod stormMod in _stormMapMods)
            {
                SourceContainer.AddModContainer(stormMod.ModContainer);

                stormMod.LoadStormFiles(cancellationToken);
            }
        }
        finally
        {
            // also after a failure, so the caches match what was loaded
            SourceContainer.LayeredDataStorage.RefreshCaches();
        }

        return true;
    }

    public void UnloadStormMapMod()
    {
        _stormMapMods.Clear();
        SourceContainer.ClearStormMapMods();
    }

    public void LoadCustomMod(ManualStormMod manualStormMod, StormLocale? gameStringsLocale)
    {
        _stormCustomMods.Add(manualStormMod);
        SourceContainer.AddModContainer(manualStormMod.ModContainer);

        try
        {
            manualStormMod.LoadStormFiles();
        }
        finally
        {
            // also after a failure, so the caches match what was loaded
            SourceContainer.LayeredDataStorage.RefreshCaches();
        }

        if (gameStringsLocale is StormLocale locale)
            manualStormMod.LoadStormGameStrings(locale);

        foreach (S2MAProperties s2maProperties in manualStormMod.GetS2MAProperties())
            _customS2MAPropertiesByTitle[s2maProperties.S2MVProperties!.HeaderTitle] = s2maProperties;
    }

    public void UnloadCustomMods()
    {
        _stormCustomMods.Clear();
        _customS2MAPropertiesByTitle.Clear();
        SourceContainer.ClearCustomMods();
    }

    public IReadOnlyList<string> GetMapTitles()
    {
        IEnumerable<string> mapTitles = _customS2MAPropertiesByTitle.Keys;

        if (_depotCache is not null)
            mapTitles = mapTitles.Concat(_depotCache.Data.S2MAPropertiesByTitle.Keys);

        // a copy, so it does not change if the depot cache is loaded again. The dictionary's order depends on the order the files were found in.
        // a custom map can have the same title as a depot cache map, the custom one is first, so its casing is kept
        return [.. mapTitles.Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase)];
    }

    public bool TryGetS2MAProperties(string mapTitle, [NotNullWhen(true)] out S2MAProperties? s2maProperties)
    {
        // the custom maps override the depot cache maps
        if (_customS2MAPropertiesByTitle.TryGetValue(mapTitle, out s2maProperties))
            return true;

        if (_depotCache is null)
        {
            s2maProperties = null;
            return false;
        }

        return _depotCache.Data.S2MAPropertiesByTitle.TryGetValue(mapTitle, out s2maProperties);
    }

    public bool FileExists(string? path, string? mpqEntryPath)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;

        string fullPath = GetFullPath(path);

        // checked without opening the file
        if (string.IsNullOrEmpty(mpqEntryPath))
            return FileExistsCore(fullPath);

        if (!TryOpenMpqArchive(fullPath, out MpqHeroesArchive? mpqHeroesArchive))
            return false;

        using (mpqHeroesArchive)
            return mpqHeroesArchive.FileEntryExists(mpqEntryPath, true);
    }

    public Stream GetFile(string path, string? mpqEntryPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        if (TryGetFile(path, mpqEntryPath, out Stream? stream))
            return stream;

        string fullPath = GetFullPath(path);

        if (string.IsNullOrEmpty(mpqEntryPath))
            throw new FileNotFoundException($"Could not find file: {fullPath}", fullPath);

        throw new FileNotFoundException($"Could not find the entry '{mpqEntryPath}' in the MPQ archive file, or the file is not an MPQ archive: {fullPath}", mpqEntryPath);
    }

    public bool TryGetFile(string? path, string? mpqEntryPath, [NotNullWhen(true)] out Stream? stream)
    {
        stream = null;

        if (string.IsNullOrWhiteSpace(path))
            return false;

        string fullPath = GetFullPath(path);

        if (string.IsNullOrEmpty(mpqEntryPath))
            return TryOpenFile(fullPath, out stream);

        if (!TryOpenMpqArchive(fullPath, out MpqHeroesArchive? mpqHeroesArchive))
            return false;

        // the decompressed entry does not depend on the archive
        using (mpqHeroesArchive)
        {
            if (!mpqHeroesArchive.TryGetEntry(mpqEntryPath, out MpqHeroesArchiveEntry? entry, true))
                return false;

            stream = mpqHeroesArchive.DecompressEntry(entry.Value);
            return true;
        }
    }

    /// <summary>
    /// Gets the full path of a file from a path that is either relative to the <c>mods</c> directory (it may start with <c>mods</c>)
    /// or starts with the <see cref="ModsDirectoryPath"/>.
    /// </summary>
    /// <param name="path">The file path.</param>
    /// <returns>The full path, which starts with the <see cref="ModsDirectoryPath"/>.</returns>
    protected virtual string GetFullPath(string path)
    {
        int modsDirectoryPathLength = PathNormalizer.GetDirectoryPrefixLength(path, ModsDirectoryPath);

        // the paths in the game data start with "mods", which is the game's own mods directory, not the ModsDirectoryPath
        string relativePath = modsDirectoryPathLength > 0
            ? PathNormalizer.NormalizePath(path.AsSpan(modsDirectoryPathLength))
            : PathNormalizer.NormalizePath(path, SourceConstants.DefaultModsDirectory);

        return Path.Join(ModsDirectoryPath, relativePath);
    }

    /// <summary>
    /// Determines if a file exists.
    /// </summary>
    /// <param name="fullPath">The full path of the file.</param>
    /// <returns><see langword="true"/> if the file exists; otherwise <see langword="false"/>.</returns>
    protected abstract bool FileExistsCore(string fullPath);

    /// <summary>
    /// Opens a file for reading.
    /// </summary>
    /// <param name="fullPath">The full path of the file.</param>
    /// <param name="stream">When this method returns, contains the <see cref="Stream"/> of the file, if it exists; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if the file exists; otherwise <see langword="false"/>.</returns>
    protected abstract bool TryOpenFile(string fullPath, [NotNullWhen(true)] out Stream? stream);

    /// <summary>
    /// Gets the <see cref="IStormMod"/> for the specified directory path.
    /// </summary>
    /// <param name="directoryPath">The full path to the directory of the <c>stormmod</c>.</param>
    /// <param name="stormModType">The type of the <c>stormmod</c>.</param>
    /// <returns>The <see cref="IStormMod"/> instance.</returns>
    protected abstract IStormMod GetStormMod(string directoryPath, StormModType stormModType);

    protected abstract IStormMod GetMpqStormMod(string name, string directoryPath, StormModType stormModType);

    /// <summary>
    /// Creates the <see cref="IDepotCache"/> for this source.
    /// </summary>
    /// <returns>The <see cref="IDepotCache"/> instance.</returns>
    protected abstract IDepotCache CreateDepotCache();

    private void AddStormMods()
    {
        _stormMods.Add(GetStormMod(Path.Combine(ModsDirectoryPath, SourceConstants.CoreStormModDirectory), StormModType.Base));
        _stormMods.Add(GetStormMod(Path.Combine(ModsDirectoryPath, SourceConstants.HeroesStormModDirectory), StormModType.Base));
        _stormMods.Add(GetStormMod(Path.Combine(ModsDirectoryPath, SourceConstants.HeroesDataStormModDirectory), StormModType.Base));
    }

    /// <summary>
    /// Opens a file as an MPQ archive. This is the one place where a file that is not an MPQ archive is treated as not found.
    /// </summary>
    /// <param name="fullPath">The full path of the file.</param>
    /// <param name="mpqHeroesArchive">When this method returns, contains the opened archive, if the file exists and is an MPQ archive; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if the file exists and is an MPQ archive that can be read; otherwise <see langword="false"/>.</returns>
    private bool TryOpenMpqArchive(string fullPath, [NotNullWhen(true)] out MpqHeroesArchive? mpqHeroesArchive)
    {
        mpqHeroesArchive = null;

        if (!TryOpenFile(fullPath, out Stream? stream))
            return false;

        try
        {
            // the stream is disposed when the archive is disposed
            mpqHeroesArchive = MpqHeroesFile.Open(stream);
            return true;
        }
        catch (Exception ex) when (ex is MpqHeroesToolException or EndOfStreamException)
        {
            // too short, or no MPQ header
            stream.Dispose();
            return false;
        }
        catch
        {
            // the archive was not created, so the stream would otherwise be left open
            stream.Dispose();
            throw;
        }
    }
}
