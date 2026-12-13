using System.Xml.Linq;

namespace Heroes.StormData;

/// <summary>
/// Builds a custom <c>stormmod</c> from data given in code instead of from files, to load with <see cref="HeroesLoader.LoadCustomMod(ManualModLoader, CancellationToken)"/>.
/// <para>
/// The data is loaded into the <see cref="StormModType.Custom"/> layer, which overrides the base and map layers.
/// </para>
/// </summary>
/// <remarks>
/// The data is copied when the mod is loaded, so adding to this instance afterwards does not change the loaded mod, and the same instance can be loaded into more than one <see cref="HeroesLoader"/>.
/// </remarks>
public sealed class ManualModLoader
{
    private const string CatalogElementName = "Catalog";
    private const string StyleFileElementName = "StyleFile";

    private readonly List<IReadOnlyList<XElement>> _elementGroups = [];
    private readonly List<IReadOnlyList<XElement>> _stormStyleElementGroups = [];
    private readonly Dictionary<StormLocale, List<string>> _gameStringsByLocale = [];
    private readonly List<string> _assetTexts = [];
    private readonly List<string> _assetFilePaths = [];
    private readonly List<string> _layoutFilePaths = [];
    private readonly List<StormMap> _stormMaps = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="ManualModLoader"/> class.
    /// </summary>
    /// <param name="name">The name of the mod, which is the <see cref="StormFile.StormModName"/> of its data.</param>
    /// <exception cref="ArgumentException"><paramref name="name"/> is <see langword="null"/>, empty, or white space.</exception>
    public ManualModLoader(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        Name = name;
    }

    /// <summary>
    /// Gets the name of the mod.
    /// </summary>
    public string Name { get; }

    internal IReadOnlyList<IReadOnlyList<XElement>> ElementGroups => _elementGroups;

    internal IReadOnlyList<IReadOnlyList<XElement>> StormStyleElementGroups => _stormStyleElementGroups;

    internal IReadOnlyDictionary<StormLocale, List<string>> GameStringsByLocale => _gameStringsByLocale;

    internal IReadOnlyList<string> AssetTexts => _assetTexts;

    internal IReadOnlyList<string> AssetFilePaths => _assetFilePaths;

    internal IReadOnlyList<string> LayoutFilePaths => _layoutFilePaths;

    internal IReadOnlyList<StormMap> StormMaps => _stormMaps;

    /// <summary>
    /// Adds XML elements, the same as the elements of a <c>gamedata</c> XML file (e.g. <c>&lt;CUnit id="HeroAbathur"&gt;</c> or <c>&lt;const id="$Value" value="1" /&gt;</c>).
    /// <para>
    /// The elements are loaded in the order they are added, so a <c>const</c> element must be added before the elements that use it.
    /// Each call is loaded as its own XML file (see <see cref="StormModContainer.LoadedXmlFiles"/>).
    /// The catalog of a class element is found from its name (e.g. <c>Effect</c> for <c>CEffectDamage</c>).
    /// </para>
    /// </summary>
    /// <param name="elements">The elements. A <c>LevelScalingArray</c> in an element is loaded with it.</param>
    /// <returns>The current <see cref="ManualModLoader"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="elements"/> is <see langword="null"/>.</exception>
    public ManualModLoader AddElements(IEnumerable<XElement> elements)
    {
        ArgumentNullException.ThrowIfNull(elements);

        _elementGroups.Add([.. elements]);

        return this;
    }

    /// <summary>
    /// Adds XML elements from XML text, the same as <see cref="AddElements(IEnumerable{XElement})"/>.
    /// </summary>
    /// <param name="xml">
    /// The elements, one after another (e.g. <c>&lt;CUnit id="A" /&gt;&lt;CUnit id="B" /&gt;</c>),
    /// or a whole <c>gamedata</c> XML file, whose <c>&lt;Catalog&gt;</c> root element's child elements are added.
    /// </param>
    /// <returns>The current <see cref="ManualModLoader"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="xml"/> is <see langword="null"/>.</exception>
    /// <exception cref="XmlException"><paramref name="xml"/> is not valid XML.</exception>
    public ManualModLoader AddElements(string xml)
    {
        ArgumentNullException.ThrowIfNull(xml);

        _elementGroups.Add(ParseElements(xml, CatalogElementName));

        return this;
    }

    /// <summary>
    /// Adds <c>.stormstyle</c> elements, the same as the elements of a <c>fontstyles.stormstyle</c> file (<c>&lt;Constant name="" /&gt;</c> and <c>&lt;Style name="" /&gt;</c>).
    /// Other elements are skipped.
    /// <para>
    /// Each call is loaded as its own file (see <see cref="StormModContainer.LoadedFontStylesFiles"/>).
    /// </para>
    /// </summary>
    /// <param name="elements">The <c>Constant</c> and <c>Style</c> elements.</param>
    /// <returns>The current <see cref="ManualModLoader"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="elements"/> is <see langword="null"/>.</exception>
    public ManualModLoader AddStormStyleElements(IEnumerable<XElement> elements)
    {
        ArgumentNullException.ThrowIfNull(elements);

        _stormStyleElementGroups.Add([.. elements]);

        return this;
    }

    /// <summary>
    /// Adds <c>.stormstyle</c> elements from XML text, the same as <see cref="AddStormStyleElements(IEnumerable{XElement})"/>.
    /// </summary>
    /// <param name="xml">
    /// The elements, one after another, or a whole <c>.stormstyle</c> file, whose <c>&lt;StyleFile&gt;</c> root element's child elements are added.
    /// </param>
    /// <returns>The current <see cref="ManualModLoader"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="xml"/> is <see langword="null"/>.</exception>
    /// <exception cref="XmlException"><paramref name="xml"/> is not valid XML.</exception>
    public ManualModLoader AddStormStyleElements(string xml)
    {
        ArgumentNullException.ThrowIfNull(xml);

        _stormStyleElementGroups.Add(ParseElements(xml, StyleFileElementName));

        return this;
    }

    /// <summary>
    /// Adds unparsed gamestrings of a locale, the same as the lines of a <c>gamestrings.txt</c> file.
    /// <para>
    /// They are loaded whenever the gamestrings of <paramref name="locale"/> are, including by every later call to <see cref="HeroesLoader.LoadGameStrings(StormLocale, CancellationToken)"/>,
    /// and when the mod is loaded if that locale's gamestrings are already loaded. A later line with the same <c>id</c> replaces the earlier value.
    /// </para>
    /// </summary>
    /// <param name="gameStrings">The lines, in the format of <c>&lt;id&gt;=&lt;value&gt;</c>.</param>
    /// <param name="locale">The locale of the gamestrings.</param>
    /// <returns>The current <see cref="ManualModLoader"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="gameStrings"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="locale"/> is not a defined <see cref="StormLocale"/> value.</exception>
    public ManualModLoader AddGameStrings(IEnumerable<string> gameStrings, StormLocale locale)
    {
        ArgumentNullException.ThrowIfNull(gameStrings);

        if (!Enum.IsDefined(locale))
            throw new ArgumentOutOfRangeException(nameof(locale), locale, $"The value is not a defined {nameof(StormLocale)}.");

        if (_gameStringsByLocale.TryGetValue(locale, out List<string>? lines))
            lines.AddRange(gameStrings);
        else
            _gameStringsByLocale[locale] = [.. gameStrings];

        return this;
    }

    /// <summary>
    /// Adds asset texts, the same as the lines of an <c>assets.txt</c> file. A later line with the same <c>id</c> replaces the earlier value.
    /// </summary>
    /// <param name="assetTexts">The lines, in the format of <c>&lt;id&gt;=&lt;value&gt;</c>.</param>
    /// <returns>The current <see cref="ManualModLoader"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="assetTexts"/> is <see langword="null"/>.</exception>
    public ManualModLoader AddAssetTexts(IEnumerable<string> assetTexts)
    {
        ArgumentNullException.ThrowIfNull(assetTexts);

        _assetTexts.AddRange(assetTexts);

        return this;
    }

    /// <summary>
    /// Adds asset files (e.g. <c>.dds</c> images) that exist on disk, so <see cref="StormCatalog.AssetFileExists(ReadOnlySpan{char})"/> and
    /// <see cref="StormCatalog.TryGetAssetFile(ReadOnlySpan{char}, out StormFile?)"/> find them.
    /// </summary>
    /// <param name="filePaths">
    /// The paths of the files. Each path is also the path the file is found by (case-insensitive, and either <c>/</c> or <c>\</c> can be used),
    /// so a path such as <c>assets/textures/image.dds</c> is found the same as a file in a <c>stormmod</c>.
    /// The <see cref="StormFile.FullPath"/> is the full path of the file, with a relative path made full from the current directory when the mod is loaded.
    /// The files are not checked when the mod is loaded.
    /// </param>
    /// <returns>The current <see cref="ManualModLoader"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="filePaths"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">A path in <paramref name="filePaths"/> is <see langword="null"/>, empty, or white space. None of the paths are added.</exception>
    /// <remarks>
    /// The files are opened by their <see cref="StormFile.FullPath"/>, so <see cref="HeroesLoader.GetFile(StormFile)"/> opens them for a file source
    /// or a source from <see cref="HeroesLoader.LoadWithEmpty"/>, but not for a CASC source.
    /// </remarks>
    public ManualModLoader AddAssetFilePaths(IEnumerable<string> filePaths)
    {
        ArgumentNullException.ThrowIfNull(filePaths);

        _assetFilePaths.AddRange(GetFilePaths(filePaths));

        return this;
    }

    /// <summary>
    /// Adds <c>.stormlayout</c> files that exist on disk, so <see cref="StormCatalog.StormLayoutFileExists(ReadOnlySpan{char})"/> and
    /// <see cref="StormCatalog.TryGetStormLayoutFile(ReadOnlySpan{char}, out StormFile?)"/> find them.
    /// </summary>
    /// <param name="filePaths">
    /// The paths of the files. Each path is also the path the file is found by (case-insensitive, and either <c>/</c> or <c>\</c> can be used),
    /// so a path such as <c>ui/layout/file.stormlayout</c> is found the same as a file in a <c>stormmod</c>.
    /// The <see cref="StormFile.FullPath"/> is the full path of the file, with a relative path made full from the current directory when the mod is loaded.
    /// The files are not checked when the mod is loaded.
    /// </param>
    /// <returns>The current <see cref="ManualModLoader"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="filePaths"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">A path in <paramref name="filePaths"/> is <see langword="null"/>, empty, or white space. None of the paths are added.</exception>
    /// <remarks>
    /// The files are opened by their <see cref="StormFile.FullPath"/>, so <see cref="HeroesLoader.GetFile(StormFile)"/> opens them for a file source
    /// or a source from <see cref="HeroesLoader.LoadWithEmpty"/>, but not for a CASC source.
    /// </remarks>
    public ManualModLoader AddLayoutFilePaths(IEnumerable<string> filePaths)
    {
        ArgumentNullException.ThrowIfNull(filePaths);

        _layoutFilePaths.AddRange(GetFilePaths(filePaths));

        return this;
    }

    /// <summary>
    /// Adds maps, the data that is otherwise from the <c>.s2ma</c> and <c>.s2mv</c> files of the depot cache, so <see cref="HeroesLoader.GetMapTitles"/>,
    /// <see cref="HeroesLoader.StormMapExists(string?, CancellationToken)"/>, and <see cref="HeroesLoader.GetStormMap(string, CancellationToken)"/> find them by their <see cref="StormMap.Name"/>.
    /// <para>
    /// A map overrides a map in the depot cache with the same title, and a map with an empty or white space title is skipped.
    /// </para>
    /// </summary>
    /// <param name="stormMaps">
    /// The maps. Their file paths (e.g. <see cref="StormMap.S2MAFilePath"/>) are kept as they are, so a relative path is relative to the <see cref="HeroesLoader.RootDirectory"/>
    /// when it is passed to the file methods (e.g. <see cref="HeroesLoader.FileExists(string?, string?)"/>).
    /// </param>
    /// <returns>The current <see cref="ManualModLoader"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="stormMaps"/> is <see langword="null"/>.</exception>
    public ManualModLoader AddStormMaps(IEnumerable<StormMap> stormMaps)
    {
        ArgumentNullException.ThrowIfNull(stormMaps);

        _stormMaps.AddRange(stormMaps);

        return this;
    }

    private static List<string> GetFilePaths(IEnumerable<string> filePaths)
    {
        List<string> paths = [.. filePaths];

        // checked now, the paths are made full paths when the mod is loaded
        if (paths.Exists(string.IsNullOrWhiteSpace))
            throw new ArgumentException("A file path is null, empty, or white space.", nameof(filePaths));

        return paths;
    }

    // either a fragment of elements, or a document with the given root element, whose child elements are used
    private static List<XElement> ParseElements(string xml, string rootElementName)
    {
        XmlReaderSettings xmlReaderSettings = new()
        {
            ConformanceLevel = ConformanceLevel.Fragment,
            IgnoreWhitespace = true,
            IgnoreComments = true,
            DtdProcessing = DtdProcessing.Prohibit,
        };

        List<XElement> elements = [];

        using (XmlReader xmlReader = XmlReader.Create(new StringReader(xml), xmlReaderSettings))
        {
            xmlReader.MoveToContent();

            while (!xmlReader.EOF)
            {
                if (xmlReader.NodeType == XmlNodeType.Element)
                    elements.Add((XElement)XNode.ReadFrom(xmlReader));
                else
                    xmlReader.Read();
            }
        }

        if (elements.Count == 1 && elements[0].Name.LocalName.Equals(rootElementName, StringComparison.Ordinal))
            return [.. elements[0].Elements()];

        return elements;
    }
}
