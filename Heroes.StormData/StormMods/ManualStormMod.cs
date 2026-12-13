using System.Xml.Linq;

namespace Heroes.StormData.StormMods;

/// <summary>
/// A <see cref="StormModType.Custom"/> <c>stormmod</c> made from the data of a <see cref="ManualModLoader"/> instead of from files.
/// <para>
/// Its data is copied from the <see cref="ManualModLoader"/> when it is created. Its files (other than the asset and layout files) do not exist,
/// their paths are made up from the mod's name (e.g. <c>custom\hdp\elements1.xml</c>), so they show where the data came from.
/// </para>
/// </summary>
[DebuggerDisplay("{DebuggerDisplay,nq}")]
internal sealed class ManualStormMod : IStormMod
{
    private const string CustomDirectory = "custom";

    private static readonly XmlReaderSettings _xmlReaderSettings = new()
    {
        IgnoreWhitespace = true,
        IgnoreComments = true,
        IgnoreProcessingInstructions = false,
        CloseInput = true,
    };

    private readonly IHeroesSource _heroesSource;

    // each one a root element with the added elements as its children, the same as a file
    private readonly List<XElement> _xmlDocuments;
    private readonly List<XElement> _stormStyleDocuments;

    private readonly Dictionary<StormLocale, string[]> _gameStringsByLocale;
    private readonly string[] _assetTexts;
    private readonly string[] _assetFilePaths;
    private readonly string[] _layoutFilePaths;
    private readonly StormMap[] _stormMaps;

    public ManualStormMod(IHeroesSource heroesSource, ManualModLoader manualModLoader)
    {
        _heroesSource = heroesSource;

        Name = manualModLoader.Name;
        RelativeStormModPath = Path.Join(CustomDirectory, Name);
        DirectoryPath = Path.Join(heroesSource.ModsDirectoryPath, RelativeStormModPath);

        ModContainer = new StormModContainer(heroesSource.SourceContainer, StormModType.Custom);

        // a new root element copies the elements that have a parent, so later changes to them are not loaded
        _xmlDocuments = [.. manualModLoader.ElementGroups.Select(x => new XElement("Catalog", x))];
        _stormStyleDocuments = [.. manualModLoader.StormStyleElementGroups.Select(x => new XElement("StyleFile", x))];

        _gameStringsByLocale = manualModLoader.GameStringsByLocale.ToDictionary(x => x.Key, x => x.Value.ToArray());
        _assetTexts = [.. manualModLoader.AssetTexts];
        _assetFilePaths = [.. manualModLoader.AssetFilePaths];
        _layoutFilePaths = [.. manualModLoader.LayoutFilePaths];
        _stormMaps = [.. manualModLoader.StormMaps];
    }

    public string Name { get; }

    public string RelativeStormModPath { get; }

    public string DirectoryPath { get; }

    public StormModContainer ModContainer { get; }

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private string DebuggerDisplay => $"{{{nameof(ManualStormMod)}, Name = \"{Name}\"}}";

    public IReadOnlyList<MapDependency> GetMapDependencies() => [];

    // the token is not used: the data is already in memory, and HeroesLoader.LoadCustomMod does not cancel loading it
    public void LoadStormFiles(CancellationToken cancellationToken = default)
    {
        // the same order as a stormmod's files (see StormModBase), so the asset texts are there for the elements
        for (int i = 0; i < _stormStyleDocuments.Count; i++)
        {
            using XmlReader xmlReader = CreateXmlReader(_stormStyleDocuments[i]);

            ModContainer.LoadFontStylesFile(xmlReader, CreateStormFile($"stormstyle{i + 1}.stormstyle"));
        }

        foreach (string layoutFilePath in _layoutFilePaths)
            ModContainer.AddStormLayoutFile(PathNormalizer.NormalizePath(layoutFilePath), CreateDiskStormFile(layoutFilePath));

        foreach (string assetFilePath in _assetFilePaths)
            ModContainer.AddAssetFile(PathNormalizer.NormalizePath(assetFilePath), CreateDiskStormFile(assetFilePath));

        if (_assetTexts.Length > 0)
        {
            using Stream stream = CreateTextStream(_assetTexts);

            ModContainer.LoadAssetsTextFile(stream, CreateStormFile(SourceConstants.AssetsTextFile));
        }

        for (int i = 0; i < _xmlDocuments.Count; i++)
        {
            using XmlReader xmlReader = CreateXmlReader(_xmlDocuments[i]);

            ModContainer.LoadXmlFile(xmlReader, CreateStormFile($"elements{i + 1}.xml"));
        }
    }

    public void LoadStormGameStrings(StormLocale stormLocale, CancellationToken cancellationToken = default)
    {
        // the data is in memory, so it is only checked once
        cancellationToken.ThrowIfCancellationRequested();

        if (!_gameStringsByLocale.TryGetValue(stormLocale, out string[]? gameStrings) || gameStrings.Length == 0)
            return;

        using Stream stream = CreateTextStream(gameStrings);

        ModContainer.LoadGameStringFile(stream, CreateStormFile(Path.Join($"{stormLocale.ToString().ToLowerInvariant()}.stormdata", SourceConstants.LocalizedDataDirectory, SourceConstants.GameStringFile)));
    }

    /// <summary>
    /// Gets the maps of this mod as <see cref="S2MAProperties"/>, the same as the maps of the depot cache. The maps with an empty or white space title are skipped.
    /// </summary>
    /// <returns>The maps, in the order they were added.</returns>
    public IEnumerable<S2MAProperties> GetS2MAProperties()
    {
        foreach (StormMap stormMap in _stormMaps)
        {
            if (string.IsNullOrWhiteSpace(stormMap.Name))
                continue;

            S2MVProperties s2mvProperties = new()
            {
                HeaderTitle = stormMap.Name,
                NameByStormLocale = new Dictionary<StormLocale, string>(stormMap.NameByLocale),
                MapLink = stormMap.MapLink,
                MapSize = new MapSize(stormMap.MapSize.X, stormMap.MapSize.Y),
                PreviewLargeImage = stormMap.ReplayPreviewImagePath,
                LoadingImage = stormMap.LoadingScreenImagePath,
                CustomLayout = stormMap.LayoutFilePath,
                CustomFrame = stormMap.LayoutLoadingScreenFrame,
                DirectoryPath = stormMap.S2MVFilePath,
            };

            yield return new S2MAProperties()
            {
                MapId = stormMap.MapId,
                DirectoryPath = stormMap.S2MAFilePath,
                S2MVProperties = s2mvProperties,
            };
        }
    }

    private static XmlReader CreateXmlReader(XElement document) => XmlReader.Create(document.CreateReader(), _xmlReaderSettings);

    // the lines of a text file (assets.txt or gamestrings.txt), read by the same reader as the files
    private static MemoryStream CreateTextStream(string[] lines) => new(Encoding.UTF8.GetBytes(string.Join('\n', lines)), false);

    // a file that does not exist, for the data that was given in code
    private StormFile CreateStormFile(string fileName)
    {
        string relativePath = Path.Join(RelativeStormModPath, fileName);

        return new StormFile()
        {
            StormModName = Name,
            RelativePath = relativePath,
            FullPath = Path.Join(_heroesSource.ModsDirectoryPath, relativePath),
        };
    }

    // a file on disk, found by the path it was given as
    private StormFile CreateDiskStormFile(string filePath) => new()
    {
        StormModName = Name,
        RelativePath = filePath,
        FullPath = Path.GetFullPath(filePath),
    };
}
