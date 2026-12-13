namespace Heroes.StormData.DepotCache;

internal sealed class CASCDepotCache : DepotCacheBase<ICASCHeroesSource>
{
    public CASCDepotCache(ICASCHeroesSource heroesSource)
        : base(heroesSource)
    {
    }

    public CASCDepotCache(IFileSystem fileSystem, ICASCHeroesSource heroesSource)
        : base(fileSystem, heroesSource)
    {
    }

    protected override void FindMapRootData(CancellationToken cancellationToken)
    {
        if (!HeroesSource.CASCHeroesStorage.CASCFolderRoot.TryGetLastDirectory(DepotCacheDirectoryPath, out CASCFolder? depotCacheFolder))
            return;

        List<CASCFile> depotCacheFiles = [.. GetDepotCacheFiles(depotCacheFolder)];
        ICASCHandlerWrapper cascHandlerWrapper = HeroesSource.CASCHeroesStorage.CASCHandlerWrapper;

        // find the s2mv files first; for an online storage, each group is downloaded at the same time before it is read
        using (cascHandlerWrapper.PrefetchFiles(depotCacheFiles.Where(file => IsS2MVFile(file.FullName)).Select(file => file.FullName), cancellationToken))
        {
            foreach (CASCFile file in depotCacheFiles)
            {
                if (!IsS2MVFile(file.FullName))
                    continue;

                cancellationToken.ThrowIfCancellationRequested();

                using Stream s2mvFile = OpenFile(file.FullName);

                AddS2MVFile(s2mvFile, file.FullName);
            }
        }

        // then the s2ma files, which are the map stormmod files
        using (cascHandlerWrapper.PrefetchFiles(depotCacheFiles.Where(file => IsS2MAFile(file.FullName)).Select(file => file.FullName), cancellationToken))
        {
            foreach (CASCFile file in depotCacheFiles)
            {
                if (!IsS2MAFile(file.FullName))
                    continue;

                cancellationToken.ThrowIfCancellationRequested();

                using Stream s2maFile = OpenFile(file.FullName);

                AddS2maFile(s2maFile, file.FullName);
            }
        }
    }

    // the files are two folders deep, e.g. depotcache/<xx>/<xx>/<hash>.s2ma
    // sorted, so the first of any duplicates (which is the one kept) is the same every time
    private static IEnumerable<CASCFile> GetDepotCacheFiles(CASCFolder depotCacheFolder) => depotCacheFolder.Folders.Values
        .SelectMany(folder => folder.Folders.Values)
        .SelectMany(innerFolder => innerFolder.Files.Values)
        .OrderBy(file => file.FullName, StringComparer.OrdinalIgnoreCase);

    private Stream OpenFile(string fileName) =>
        HeroesSource.CASCHeroesStorage.CASCHandlerWrapper.OpenFile(fileName) ?? throw new HeroesStormDataException($"Could not open depot cache file: {fileName}");
}
