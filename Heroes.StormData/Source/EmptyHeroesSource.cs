namespace Heroes.StormData.Source;

/// <summary>
/// A source with no <c>stormmods</c> and no depot cache, so its data only comes from custom <c>stormmods</c>.
/// <para>
/// Its files are files on disk: a relative path is relative to the <see cref="HeroesSourceBase.ModsDirectoryPath"/>, and is used as it is (it is not made lowercase, and a leading <c>mods</c> directory is not removed).
/// </para>
/// </summary>
internal sealed class EmptyHeroesSource : HeroesSourceBase, IFileHeroesSource
{
    private readonly IFileSystem _fileSystem;

    public EmptyHeroesSource(string rootDirectoryPath, IStormModFactory stormModFactory)
        : this(new FileSystem(), rootDirectoryPath, stormModFactory)
    {
    }

    public EmptyHeroesSource(IFileSystem fileSystem, string rootDirectoryPath, IStormModFactory stormModFactory)
        : base(rootDirectoryPath, stormModFactory, false)
    {
        _fileSystem = fileSystem;
    }

    // used for the mapmod of a custom map
    protected override IStormMod GetStormMod(string directoryPath, StormModType stormModType) => StormModFactory.CreateFileStormMod(this, directoryPath, stormModType);

    protected override IStormMod GetMpqStormMod(string name, string directoryPath, StormModType stormModType) => StormModFactory.CreateFileMpqStormMod(this, name, directoryPath, stormModType);

    protected override IDepotCache CreateDepotCache() => new EmptyDepotCache();

    protected override string GetFullPath(string path) => _fileSystem.Path.GetFullPath(path, ModsDirectoryPath);

    protected override bool FileExistsCore(string fullPath) => _fileSystem.File.Exists(fullPath);

    protected override bool TryOpenFile(string fullPath, [NotNullWhen(true)] out Stream? stream)
    {
        // a directory is not a file, opening it would throw an UnauthorizedAccessException, the same as a file that cannot be read
        if (_fileSystem.Directory.Exists(fullPath))
        {
            stream = null;

            return false;
        }

        try
        {
            stream = _fileSystem.File.OpenRead(fullPath);

            return true;
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            stream = null;

            return false;
        }
    }
}
