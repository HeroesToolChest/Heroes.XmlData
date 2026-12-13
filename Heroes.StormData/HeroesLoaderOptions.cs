namespace Heroes.StormData;

/// <summary>
/// Describes what a <see cref="HeroesLoader"/> should have loaded. Used by <see cref="HeroesLoader.Load(HeroesLoaderOptions, CancellationToken)"/>,
/// which loads everything in the correct order and loads the gamestrings only once.
/// </summary>
public sealed class HeroesLoaderOptions
{
    /// <summary>
    /// <para>Gets the title (<c>enUS</c>) of the <c>mapmod</c> to load. Is case-insensitive. Can be found from <see cref="HeroesLoader.GetMapTitles"/>.</para>
    /// <para>If <see langword="null"/>, the currently loaded <c>mapmod</c> (if any) is left unchanged.</para>
    /// </summary>
    public string? MapTitle { get; init; }

    /// <summary>
    /// <para>Gets the locale of the gamestrings to load.</para>
    /// <para>If <see langword="null"/>, the currently loaded gamestrings locale (if any) is kept.</para>
    /// </summary>
    public StormLocale? GameStringsLocale { get; init; }
}
