namespace Heroes.StormData.Source;

internal interface IHeroesSource
{
    /// <summary>
    /// Gets the full path to the <c>mods</c> directory.
    /// </summary>
    string ModsDirectoryPath { get; }

    /// <summary>
    /// Gets the container that holds all data across all the mods.
    /// </summary>
    SourceContainer SourceContainer { get; }

    IStormModFactory StormModFactory { get; }

    /// <summary>
    /// Gets the <c>stormmods</c> of the loaded map in load order, the dependencies first and the map's own <c>stormmod</c> last. Empty if no map is loaded.
    /// </summary>
    IReadOnlyList<IStormMod> StormMapMods { get; }

    /// <summary>
    /// Gets the custom <c>stormmods</c> in the order they were loaded. Empty if none are loaded.
    /// </summary>
    IReadOnlyList<IStormMod> StormCustomMods { get; }

    /// <summary>
    /// Adds the containers of the base <c>stormmods</c> (<c>core</c>, <c>heroes</c>, and <c>heroesdata</c>) and loads their files, in that order,
    /// along with the <c>stormmods</c> they include. It must only be called once, because the data would be added a second time.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel loading. It is checked between files, and it also cancels the downloads of an online storage.</param>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled. The data read before the cancel stays loaded.</exception>
    void LoadStormMods(CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads the map files (<c>.s2ma</c> and <c>.s2mv</c>) from the depot cache, replacing any that were loaded before.
    /// It must be called before the map methods (<see cref="GetMapTitles"/>, <see cref="TryGetS2MAProperties"/>, and <see cref="LoadStormMapMod"/>) find any map.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel loading. It is checked between files, and it also cancels the downloads of an online storage.</param>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled. The maps found before the cancel are kept.</exception>
    void LoadDepotCache(CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes all the loaded gamestrings, then loads the gamestrings of a locale from the base, map, and custom <c>stormmods</c>.
    /// If loading throws, a cancel included, all the gamestrings are removed again, so none from part of the locale are left.
    /// </summary>
    /// <param name="stormLocale">The locale of the gamestrings to load.</param>
    /// <param name="cancellationToken">A token to cancel loading, checked before each <c>stormmod's</c> file.</param>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled.</exception>
    void LoadGameStrings(StormLocale stormLocale, CancellationToken cancellationToken = default);

    /// <summary>
    /// Unloads the current map <c>stormmods</c>, then loads the map <c>stormmods</c> of the given map title.
    /// The depot cache must be loaded first.
    /// </summary>
    /// <param name="mapTitle">The map's title (<c>enUS</c>). Is not case-sensitive.</param>
    /// <param name="cancellationToken">A token to cancel loading. It is checked between files, and it also cancels the downloads of an online storage.</param>
    /// <returns><see langword="true"/> if the map was found and loaded; otherwise <see langword="false"/> and the current map <c>stormmods</c> are left loaded.</returns>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="cancellationToken"/> was canceled. The previous map <c>stormmods</c> were already unloaded, and the data of the new ones read before the cancel stays loaded.
    /// </exception>
    bool LoadStormMapMod(string mapTitle, CancellationToken cancellationToken = default);

    /// <summary>
    /// Unloads the map <c>stormmods</c> and all their data.
    /// </summary>
    void UnloadStormMapMod();

    /// <summary>
    /// Adds the container of a custom <c>stormmod</c> and loads its data into the custom layer, after the custom <c>stormmods</c> that are already loaded.
    /// Its maps are found by the map methods (<see cref="GetMapTitles"/> and <see cref="TryGetS2MAProperties"/>) before the maps of the depot cache.
    /// </summary>
    /// <param name="manualStormMod">The custom <c>stormmod</c>.</param>
    /// <param name="gameStringsLocale">The locale of the loaded gamestrings, whose gamestrings are loaded from the <c>stormmod</c>, or <see langword="null"/> if none are loaded.</param>
    void LoadCustomMod(ManualStormMod manualStormMod, StormLocale? gameStringsLocale);

    /// <summary>
    /// Unloads the custom <c>stormmods</c>, all their data, and their maps.
    /// </summary>
    void UnloadCustomMods();

    /// <summary>
    /// Gets the titles (<c>enUS</c>) of the maps found in the depot cache and the custom <c>stormmods</c>, sorted by <see cref="StringComparer.OrdinalIgnoreCase"/>.
    /// The depot cache maps are not included until the depot cache is loaded.
    /// </summary>
    /// <returns>A new list of the map titles.</returns>
    IReadOnlyList<string> GetMapTitles();

    /// <summary>
    /// Gets the <see cref="S2MAProperties"/> of a map from the custom <c>stormmods</c>, then from the depot cache. Only maps that have a matching <see cref="S2MVProperties"/> are found.
    /// </summary>
    /// <param name="mapTitle">The map's title (<c>enUS</c>). Is case-insensitive.</param>
    /// <param name="s2maProperties">When this method returns, contains the <see cref="S2MAProperties"/> of the map, if found; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if the map was found; otherwise <see langword="false"/>. A depot cache map is not found until the depot cache is loaded.</returns>
    bool TryGetS2MAProperties(string mapTitle, [NotNullWhen(true)] out S2MAProperties? s2maProperties);

    /// <summary>
    /// Determines if a file, or an entry in an MPQ archive file, exists.
    /// </summary>
    /// <param name="path">
    /// The file path, relative to the <c>mods</c> directory (it may start with <c>mods</c>) or starting with the <see cref="ModsDirectoryPath"/>.
    /// For a file source, it may also be an absolute path.
    /// </param>
    /// <param name="mpqEntryPath">The path of an entry in the MPQ archive file at <paramref name="path"/>, or <see langword="null"/> or empty if <paramref name="path"/> is the file itself.</param>
    /// <returns>
    /// <see langword="true"/> if the file exists; otherwise <see langword="false"/>, which includes <paramref name="path"/> being <see langword="null"/> or whitespace,
    /// <paramref name="path"/> being a directory, and a file at <paramref name="path"/> that is not an MPQ archive when <paramref name="mpqEntryPath"/> is given.
    /// </returns>
    bool FileExists(string? path, string? mpqEntryPath);

    /// <summary>
    /// Opens a file, or an entry in an MPQ archive file, for reading.
    /// </summary>
    /// <param name="path">
    /// The file path, relative to the <c>mods</c> directory (it may start with <c>mods</c>) or starting with the <see cref="ModsDirectoryPath"/>.
    /// For a file source, it may also be an absolute path.
    /// </param>
    /// <param name="mpqEntryPath">The path of an entry in the MPQ archive file at <paramref name="path"/>, or <see langword="null"/> or empty if <paramref name="path"/> is the file itself.</param>
    /// <returns>The <see cref="Stream"/> of the file.</returns>
    /// <exception cref="ArgumentException"><paramref name="path"/> is <see langword="null"/>, empty, or whitespace.</exception>
    /// <exception cref="FileNotFoundException">
    /// The file was not found (in the same cases that <see cref="FileExists(string?, string?)"/> returns <see langword="false"/>).
    /// </exception>
    /// <exception cref="MpqHeroesToolException">The entry exists, but could not be decompressed.</exception>
    Stream GetFile(string path, string? mpqEntryPath);

    /// <summary>
    /// Opens a file, or an entry in an MPQ archive file, for reading, if it exists.
    /// </summary>
    /// <param name="path">
    /// The file path, relative to the <c>mods</c> directory (it may start with <c>mods</c>) or starting with the <see cref="ModsDirectoryPath"/>.
    /// For a file source, it may also be an absolute path.
    /// </param>
    /// <param name="mpqEntryPath">The path of an entry in the MPQ archive file at <paramref name="path"/>, or <see langword="null"/> or empty if <paramref name="path"/> is the file itself.</param>
    /// <param name="stream">When this method returns, contains the <see cref="Stream"/> of the file, if it exists; otherwise, <see langword="null"/>.</param>
    /// <returns>
    /// <see langword="true"/> if the file exists; otherwise <see langword="false"/>, in the same cases as <see cref="FileExists(string?, string?)"/>.
    /// </returns>
    /// <exception cref="MpqHeroesToolException">The entry exists, but could not be decompressed.</exception>
    bool TryGetFile(string? path, string? mpqEntryPath, [NotNullWhen(true)] out Stream? stream);
}
