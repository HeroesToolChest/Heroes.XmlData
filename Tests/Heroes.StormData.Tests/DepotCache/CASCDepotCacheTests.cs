namespace Heroes.StormData.DepotCache.Tests;

[TestClass]
internal sealed class CASCDepotCacheTests
{
    private const string VolskayaS2MVFile = "94a00.s2mv";
    private const string CursedHollowS2MVFile = "81f5f8.s2mv";
    private const string VolskayaS2MAFile = "8d554.s2ma";
    private const string CursedHollowS2MAFile = "b90c6.s2ma";
    private const string ModsDirectory = "mods";

    private static readonly string _testFilesDirectoryPath = Path.Combine("TestFiles", "DepotCache");
    private static readonly string _depotCacheDirectoryPath = Path.Combine(ModsDirectory, "core.stormmod", "base.stormdata", "depotcache");

    private readonly ICASCHeroesSource _heroesSource = Substitute.For<ICASCHeroesSource>();
    private readonly ICASCHeroesStorage _cascHeroesStorage = Substitute.For<ICASCHeroesStorage>();
    private readonly ICASCHandlerWrapper _cascHandlerWrapper = Substitute.For<ICASCHandlerWrapper>();
    private readonly CASCFolder _cascFolderRoot = new("root");

    // the paths of the files opened, in order
    private readonly List<string> _openedFiles = [];

    // run when a file is opened, with its path
    private Action<string>? _onOpen;

    public CASCDepotCacheTests()
    {
        _cascHeroesStorage.CASCFolderRoot.Returns(_cascFolderRoot);
        _cascHeroesStorage.CASCHandlerWrapper.Returns(_cascHandlerWrapper);

        _heroesSource.ModsDirectoryPath.Returns(ModsDirectory);
        _heroesSource.CASCHeroesStorage.Returns(_cascHeroesStorage);
    }

    [TestMethod]
    public void LoadDepotCache_S2MVAndS2MAFiles_LoadsTheMap()
    {
        // arrange
        AddTestFile(VolskayaS2MVFile);
        AddTestFile(VolskayaS2MAFile);

        CASCDepotCache cascDepotCache = new(_heroesSource);

        // act
        cascDepotCache.LoadDepotCache();

        // assert
        cascDepotCache.Data.S2MAPropertiesByTitle.Should().ContainKey("Volskaya Foundry").WhoseValue.S2MVProperties.Should().NotBeNull();
    }

    [TestMethod]
    public void LoadDepotCache_WithToken_PassesItToTheS2MVAndS2MAPrefetches()
    {
        // arrange
        AddTestFile(VolskayaS2MVFile);
        AddTestFile(VolskayaS2MAFile);

        CASCDepotCache cascDepotCache = new(_heroesSource);
        using CancellationTokenSource cancellationTokenSource = new();

        // act
        cascDepotCache.LoadDepotCache(cancellationTokenSource.Token);

        // assert
        _cascHandlerWrapper.Received(2).PrefetchFiles(Arg.Any<IEnumerable<string>>(), cancellationTokenSource.Token);
    }

    [TestMethod]
    public void LoadDepotCache_CanceledWhileReadingS2MVFiles_StopsBeforeTheNextFileAndReleasesThePrefetch()
    {
        // arrange
        // the files are read in path order, so Cursed Hollow (81/f5) is read before Volskaya (94/a0)
        string cursedHollowFilePath = AddTestFile(CursedHollowS2MVFile);
        AddTestFile(VolskayaS2MVFile);
        AddTestFile(VolskayaS2MAFile);

        using CancellationTokenSource cancellationTokenSource = new();
        IDisposable prefetchScope = Substitute.For<IDisposable>();
        _cascHandlerWrapper.PrefetchFiles(Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>()).Returns(prefetchScope);
        _onOpen = _ => cancellationTokenSource.Cancel();

        CASCDepotCache cascDepotCache = new(_heroesSource);

        // act
        Action act = () => cascDepotCache.LoadDepotCache(cancellationTokenSource.Token);

        // assert
        act.Should().Throw<OperationCanceledException>();
        _openedFiles.Should().Equal(cursedHollowFilePath);
        cascDepotCache.Data.S2MVPropertiesByDependencyKey.Should().ContainSingle();
        cascDepotCache.Data.S2MAProperties.Should().BeEmpty();
        prefetchScope.Received(1).Dispose();
    }

    [TestMethod]
    public void LoadDepotCache_CanceledWhileReadingS2MAFiles_StopsBeforeTheNextFileAndReleasesThePrefetch()
    {
        // arrange
        // the files are read in path order, so Volskaya (8d/55) is read before Cursed Hollow (b9/0c)
        string s2mvFilePath = AddTestFile(VolskayaS2MVFile);
        string volskayaFilePath = AddTestFile(VolskayaS2MAFile);
        AddTestFile(CursedHollowS2MAFile);

        using CancellationTokenSource cancellationTokenSource = new();
        IDisposable prefetchScope = Substitute.For<IDisposable>();
        _cascHandlerWrapper.PrefetchFiles(Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>()).Returns(prefetchScope);
        _onOpen = path =>
        {
            if (path.EndsWith(".s2ma", StringComparison.OrdinalIgnoreCase))
                cancellationTokenSource.Cancel();
        };

        CASCDepotCache cascDepotCache = new(_heroesSource);

        // act
        Action act = () => cascDepotCache.LoadDepotCache(cancellationTokenSource.Token);

        // assert
        act.Should().Throw<OperationCanceledException>();
        _openedFiles.Should().Equal(s2mvFilePath, volskayaFilePath);
        cascDepotCache.Data.S2MAProperties.Should().ContainSingle().Which.MapId.Should().Be("Volskaya");

        // the s2mv prefetch was released when its files were read, and the s2ma prefetch when the cancel was thrown
        prefetchScope.Received(2).Dispose();
    }

    // adds a test file to the folder tree and to the storage, two folders deep as in the depot cache (e.g. depotcache/94/a0/94a00.s2mv)
    private string AddTestFile(string fileName)
    {
        string filePath = Path.Combine([_depotCacheDirectoryPath, fileName[..2], fileName[2..4], fileName]);
        byte[] data = File.ReadAllBytes(Path.Combine(_testFilesDirectoryPath, fileName));

        _cascFolderRoot.AddFile(filePath);
        _cascHandlerWrapper.OpenFile(filePath).Returns(_ =>
        {
            _openedFiles.Add(filePath);
            _onOpen?.Invoke(filePath);

            return new MemoryStream(data, writable: false);
        });

        return filePath;
    }
}
