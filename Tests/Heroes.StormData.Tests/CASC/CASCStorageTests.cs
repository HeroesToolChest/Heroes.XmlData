using System.Buffers.Binary;
using TACTLib.Core;
using TACTLib.Core.Key;
using TACTLib.Core.Product.MNDX;
using TACTLib.Protocol;

namespace Heroes.StormData.CASC.Tests;

[TestClass]
public sealed class CASCStorageTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("mods/core.stormmod/base.stormdata/gamedata.xml", "mods/core.stormmod/base.stormdata/gamedata.xml")]
    [DataRow("mods\\core.stormmod\\base.stormdata\\gamedata.xml", "mods/core.stormmod/base.stormdata/gamedata.xml")]
    [DataRow("mods/core.stormmod\\base.stormdata/gamedata.xml", "mods/core.stormmod/base.stormdata/gamedata.xml")]
    [DataRow("/mods//core.stormmod///gamedata.xml/", "mods/core.stormmod/gamedata.xml")]
    [DataRow("\\mods\\\\gamedata.xml\\", "mods/gamedata.xml")]
    [DataRow("gamedata.xml", "gamedata.xml")]
    [DataRow("/", "")]
    [DataRow("\\/", "")]
    [DataRow("", "")]
    public void NormalizePath_Path_ReturnsPathWithSlashesAndNoEmptyNames(string path, string expected)
    {
        // act
        string result = CASCStorage.NormalizePath(path);

        // assert
        result.Should().Be(expected);
    }

    [TestMethod]
    public void NormalizePath_NormalizedPath_ReturnsSameInstance()
    {
        // arrange
        string path = "mods/core.stormmod/base.stormdata/gamedata.xml";

        // act
        string result = CASCStorage.NormalizePath(path);

        // assert
        result.Should().BeSameAs(path);
    }

    [TestMethod]
    public void CreateFolderTree_PathsWithEitherSeparatorAndEmptyNames_FilesAreUnderTheSameFolders()
    {
        // arrange
        List<MNDXEntry> entries = CreateEntries("mods\\a\\one.xml", "/mods/a//two.xml", "mods/b/three.xml/");

        // act
        CASCFolder root = CASCStorage.CreateFolderTree(entries);

        // assert
        root.Folders.Keys.Should().BeEquivalentTo(["mods"]);
        root.Files.Should().BeEmpty();

        CASCFolder mods = root.GetFolder("mods")!;
        mods.Folders.Keys.Should().BeEquivalentTo(["a", "b"]);

        mods.GetFolder("a")!.Files.Values.Select(file => file.FullName).Should().BeEquivalentTo(["mods/a/one.xml", "mods/a/two.xml"]);
        mods.GetFolder("b")!.Files.Values.Select(file => file.FullName).Should().BeEquivalentTo(["mods/b/three.xml"]);
    }

    [TestMethod]
    public void CreateFolderTree_PathsWithEitherSeparator_FoldersAreFoundByTryGetLastDirectory()
    {
        // arrange
        List<MNDXEntry> entries = CreateEntries("mods\\a\\one.xml", "mods/b/two.xml");

        // act
        CASCFolder root = CASCStorage.CreateFolderTree(entries);

        // assert
        root.TryGetLastDirectory("mods/a", out CASCFolder? folderA).Should().BeTrue();
        folderA!.GetFile("one.xml").Should().NotBeNull();
        root.TryGetLastDirectory("mods\\b", out CASCFolder? folderB).Should().BeTrue();
        folderB!.GetFile("two.xml").Should().NotBeNull();
    }

    [TestMethod]
    public void CreateFolderTree_OnlySeparatorsOrEmpty_NothingIsAdded()
    {
        // arrange
        List<MNDXEntry> entries = CreateEntries("/", "\\", "//", string.Empty);

        // act
        CASCFolder root = CASCStorage.CreateFolderTree(entries);

        // assert
        root.Folders.Should().BeEmpty();
        root.Files.Should().BeEmpty();
    }

    [TestMethod]
    public void CreateFolderTree_ConsecutiveEntriesInSameFolderWithDifferentCase_FilesAreInOneFolder()
    {
        // arrange
        List<MNDXEntry> entries = CreateEntries("mods/a/one.xml", "MODS/A/two.xml", "Mods/a/three.xml");

        // act
        CASCFolder root = CASCStorage.CreateFolderTree(entries);

        // assert
        root.Folders.Should().ContainSingle();
        CASCFolder mods = root.GetFolder("mods")!;
        mods.Name.Should().Be("mods");
        mods.Folders.Should().ContainSingle();
        mods.GetFolder("a")!.Files.Values.Select(file => file.FullName).Should().BeEquivalentTo(["mods/a/one.xml", "MODS/A/two.xml", "Mods/a/three.xml"]);
    }

    [TestMethod]
    public void CreateFolderTree_EntriesNotGroupedByFolder_EachFileIsInItsFolder()
    {
        // arrange
        List<MNDXEntry> entries = CreateEntries(
            "mods/a/one.xml",
            "mods/b/two.xml",
            "mods/a/three.xml",
            "readme.txt",
            "mods/a/four.xml",
            "mods/a/sub/five.xml",
            "mods/a/six.xml",
            "mods/ab/seven.xml",
            "mods/a/eight.xml",
            "other.txt");

        // act
        CASCFolder root = CASCStorage.CreateFolderTree(entries);

        // assert
        root.Files.Values.Select(file => file.FullName).Should().BeEquivalentTo(["readme.txt", "other.txt"]);

        CASCFolder mods = root.GetFolder("mods")!;
        mods.Files.Should().BeEmpty();
        mods.Folders.Keys.Should().BeEquivalentTo(["a", "b", "ab"]);

        CASCFolder folderA = mods.GetFolder("a")!;
        folderA.Files.Values.Select(file => file.FullName).Should().BeEquivalentTo(["mods/a/one.xml", "mods/a/three.xml", "mods/a/four.xml", "mods/a/six.xml", "mods/a/eight.xml"]);
        folderA.GetFolder("sub")!.Files.Values.Select(file => file.FullName).Should().BeEquivalentTo(["mods/a/sub/five.xml"]);
        mods.GetFolder("b")!.Files.Values.Select(file => file.FullName).Should().BeEquivalentTo(["mods/b/two.xml"]);
        mods.GetFolder("ab")!.Files.Values.Select(file => file.FullName).Should().BeEquivalentTo(["mods/ab/seven.xml"]);
    }

    [TestMethod]
    public void CreateFolderTree_SamePathTwiceInARowWithDifferentCase_FirstIsKept()
    {
        // arrange
        List<MNDXEntry> entries = CreateEntries("mods/a/one.xml", "MODS/A/ONE.XML");

        // act
        CASCFolder root = CASCStorage.CreateFolderTree(entries);

        // assert
        root.GetFolder("mods")!.GetFolder("a")!.Files.Values.Should().ContainSingle().Which.FullName.Should().Be("mods/a/one.xml");
    }

    [TestMethod]
    public void CreateEntriesByPath_PathsWithEitherSeparatorAndEmptyNames_KeysAreNormalizedPaths()
    {
        // arrange
        List<MNDXEntry> entries = CreateEntries("mods\\a\\one.xml", "/mods/a//two.xml", "mods/b/three.xml/", "/");

        // act
        Dictionary<string, MNDXEntry> entriesByPath = CASCStorage.CreateEntriesByPath(entries);

        // assert
        entriesByPath.Keys.Should().BeEquivalentTo(["mods/a/one.xml", "mods/a/two.xml", "mods/b/three.xml"]);
        entriesByPath["mods/a/one.xml"].Should().BeSameAs(entries[0]);
    }

    [TestMethod]
    public void CreateEntriesByPath_PathsThatDifferOnlyByCaseOrSeparator_FirstIsKept()
    {
        // arrange
        List<MNDXEntry> entries = CreateEntries("mods/a/one.xml", "MODS/A/ONE.XML", "mods\\a\\one.xml");

        // act
        Dictionary<string, MNDXEntry> entriesByPath = CASCStorage.CreateEntriesByPath(entries);

        // assert
        entriesByPath.Should().ContainSingle();
        entriesByPath["mods/a/one.xml"].Should().BeSameAs(entries[0]);
    }

    [TestMethod]
    public void CreateFolderTreeAndCreateEntriesByPath_SameEntries_EveryFileOfTheTreeIsALookupPath()
    {
        // arrange
        List<MNDXEntry> entries = CreateEntries(
            "mods\\a\\one.xml",
            "/mods/a//two.xml",
            "mods/b/three.xml/",
            "MODS/B/THREE.XML",
            "Mods/A/One.xml",
            "readme.txt",
            "/",
            string.Empty);

        // act
        CASCFolder root = CASCStorage.CreateFolderTree(entries);
        Dictionary<string, MNDXEntry> entriesByPath = CASCStorage.CreateEntriesByPath(entries);

        // assert
        List<string> treeFiles = [.. GetFullNames(root)];

        treeFiles.Should().BeEquivalentTo(entriesByPath.Keys);
        treeFiles.Should().OnlyContain(fullName => CASCStorage.NormalizePath(fullName) == fullName);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    public void CreateCDNClient_NoCacheDirectory_ReturnsHttpClient(string? cacheDirectory)
    {
        // arrange
        CASCStorageConfig config = HeroesLoader.GetOnlineCASCConfig(false);
        config.CacheDirectory = cacheDirectory;
        ICDNClient httpCDNClient = Substitute.For<ICDNClient>();

        // act
        ICDNClient result = CASCStorage.CreateCDNClient(config, httpCDNClient);

        // assert
        result.Should().BeSameAs(httpCDNClient);
    }

    [TestMethod]
    public void CreateCDNClient_CacheDirectoryWithDefaultLimits_ReturnsCachingClientWithThem()
    {
        // arrange
        CASCStorageConfig config = HeroesLoader.GetOnlineCASCConfig(false);
        config.CacheDirectory = "cache";

        // act
        ICDNClient result = CASCStorage.CreateCDNClient(config, Substitute.For<ICDNClient>());

        // assert
        CachingCDNClient cachingCDNClient = result.Should().BeOfType<CachingCDNClient>().Subject;
        cachingCDNClient.CacheDirectory.Should().Be(Path.GetFullPath("cache"));
        cachingCDNClient.MaxCacheSize.Should().Be(CASCStorageConfig.DefaultCacheMaxSize);
        cachingCDNClient.MaxUnusedAge.Should().Be(CASCStorageConfig.DefaultCacheMaxUnusedAge);
    }

    [TestMethod]
    public void CreateCDNClient_CacheDirectoryWithChangedLimits_ReturnsCachingClientWithThem()
    {
        // arrange
        CASCStorageConfig config = HeroesLoader.GetCASCConfig("heroes");
        config.DownloadMissingLocalFiles = true;
        config.CacheDirectory = "cache";
        config.CacheMaxSize = null;
        config.CacheMaxUnusedAge = TimeSpan.FromDays(7);

        // act
        ICDNClient result = CASCStorage.CreateCDNClient(config, Substitute.For<ICDNClient>());

        // assert
        CachingCDNClient cachingCDNClient = result.Should().BeOfType<CachingCDNClient>().Subject;
        cachingCDNClient.MaxCacheSize.Should().BeNull();
        cachingCDNClient.MaxUnusedAge.Should().Be(TimeSpan.FromDays(7));
    }

    [TestMethod]
    public void PruneCache_NoCachingClient_ReturnsNull()
    {
        // act
        CDNCachePruneResult? result = CASCStorage.PruneCache(null);

        // assert
        result.Should().BeNull();
    }

    [TestMethod]
    public void PruneCache_CachingClientFromConfig_DeletesFilesUnusedLongerThanTheConfigAllows()
    {
        // arrange
        string cacheDirectory = Path.Combine(Path.GetTempPath(), "Heroes.StormData.Tests", Guid.NewGuid().ToString("N"));

        try
        {
            CASCStorageConfig config = HeroesLoader.GetOnlineCASCConfig(false);
            config.CacheDirectory = cacheDirectory;
            config.CacheMaxUnusedAge = TimeSpan.FromDays(30);

            string unusedFilePath = CreateCacheFile(cacheDirectory, "abcdef01", 10, DateTime.UtcNow.AddDays(-31));
            string usedFilePath = CreateCacheFile(cacheDirectory, "12345678", 20, DateTime.UtcNow.AddDays(-1));

            CachingCDNClient cachingCDNClient = (CachingCDNClient)CASCStorage.CreateCDNClient(config, Substitute.For<ICDNClient>());

            // act
            CDNCachePruneResult? result = CASCStorage.PruneCache(cachingCDNClient);

            // assert
            result.Should().Be(new CDNCachePruneResult(1, 10, 1, 20));
            File.Exists(unusedFilePath).Should().BeFalse();
            File.Exists(usedFilePath).Should().BeTrue();
        }
        finally
        {
            if (Directory.Exists(cacheDirectory))
                Directory.Delete(cacheDirectory, true);
        }
    }

    [TestMethod]
    public void TryGetFileSize_FilesInEncodingTable_ReturnsTrueWithEachFilesSize()
    {
        // arrange
        Dictionary<string, MNDXEntry> entriesByPath = CASCStorage.CreateEntriesByPath(
        [
            CreateEntry("mods/a/one.xml", 1),
            CreateEntry("mods/a/two.xml", 2),
            CreateEntry("mods/b/three.xml", 3),
        ]);
        EncodingHandler encodingHandler = CreateEncodingHandler((CreateKey(1), 100), (CreateKey(2), 0), (CreateKey(3), 123456));

        // act
        bool oneFound = CASCStorage.TryGetFileSize(entriesByPath, encodingHandler, "mods/a/one.xml", out long oneSize);
        bool twoFound = CASCStorage.TryGetFileSize(entriesByPath, encodingHandler, "mods/a/two.xml", out long twoSize);
        bool threeFound = CASCStorage.TryGetFileSize(entriesByPath, encodingHandler, "mods/b/three.xml", out long threeSize);

        // assert
        oneFound.Should().BeTrue();
        oneSize.Should().Be(100);
        twoFound.Should().BeTrue();
        twoSize.Should().Be(0);
        threeFound.Should().BeTrue();
        threeSize.Should().Be(123456);
    }

    [TestMethod]
    [DataRow("MODS/A/ONE.XML")]
    [DataRow("mods\\a\\one.xml")]
    [DataRow("/mods//a/one.xml/")]
    public void TryGetFileSize_PathWithOtherCaseOrSeparators_ReturnsTrueWithSize(string path)
    {
        // arrange
        Dictionary<string, MNDXEntry> entriesByPath = CASCStorage.CreateEntriesByPath([CreateEntry("mods/a/one.xml", 1)]);
        EncodingHandler encodingHandler = CreateEncodingHandler((CreateKey(1), 100));

        // act
        bool result = CASCStorage.TryGetFileSize(entriesByPath, encodingHandler, path, out long size);

        // assert
        result.Should().BeTrue();
        size.Should().Be(100);
    }

    [TestMethod]
    public void TryGetFileSize_SizeAboveIntMaxValue_ReturnsWholeSize()
    {
        // arrange
        Dictionary<string, MNDXEntry> entriesByPath = CASCStorage.CreateEntriesByPath([CreateEntry("mods/a/large.bin", 1)]);
        EncodingHandler encodingHandler = CreateEncodingHandler((CreateKey(1), uint.MaxValue));

        // act
        bool result = CASCStorage.TryGetFileSize(entriesByPath, encodingHandler, "mods/a/large.bin", out long size);

        // assert
        result.Should().BeTrue();
        size.Should().Be(uint.MaxValue);
    }

    [TestMethod]
    [DataRow("mods/a/missing.xml")]
    [DataRow("mods/a")]
    [DataRow("")]
    public void TryGetFileSize_PathNotInStorage_ReturnsFalseWithZeroSize(string path)
    {
        // arrange
        Dictionary<string, MNDXEntry> entriesByPath = CASCStorage.CreateEntriesByPath([CreateEntry("mods/a/one.xml", 1)]);
        EncodingHandler encodingHandler = CreateEncodingHandler((CreateKey(1), 100));

        // act
        bool result = CASCStorage.TryGetFileSize(entriesByPath, encodingHandler, path, out long size);

        // assert
        result.Should().BeFalse();
        size.Should().Be(0);
    }

    [TestMethod]
    public void TryGetFileSize_KeyNotInEncodingTable_ReturnsFalseWithZeroSize()
    {
        // arrange
        Dictionary<string, MNDXEntry> entriesByPath = CASCStorage.CreateEntriesByPath([CreateEntry("mods/a/one.xml", 2)]);
        EncodingHandler encodingHandler = CreateEncodingHandler((CreateKey(1), 100), (CreateKey(3), 300));

        // act
        bool result = CASCStorage.TryGetFileSize(entriesByPath, encodingHandler, "mods/a/one.xml", out long size);

        // assert
        result.Should().BeFalse();
        size.Should().Be(0);
    }

    [TestMethod]
    public void TryGetFileSize_NoEncodingHandler_ReturnsFalseWithZeroSize()
    {
        // arrange
        Dictionary<string, MNDXEntry> entriesByPath = CASCStorage.CreateEntriesByPath([CreateEntry("mods/a/one.xml", 1)]);

        // act
        bool result = CASCStorage.TryGetFileSize(entriesByPath, null, "mods/a/one.xml", out long size);

        // assert
        result.Should().BeFalse();
        size.Should().Be(0);
    }

    [TestMethod]
    public async Task OpenFileCoreAsync_FileInStorage_OpensItsContentKeyWithToken()
    {
        // arrange
        Dictionary<string, MNDXEntry> entriesByPath = CASCStorage.CreateEntriesByPath([CreateEntry("mods/a/one.xml", 1), CreateEntry("mods/a/two.xml", 2)]);
        using PrefetchedFiles prefetchedFiles = new();
        using CancellationTokenSource cancellationTokenSource = new();
        using MemoryStream contents = new([1, 2, 3]);

        List<(FullKey Key, CancellationToken Token)> calls = [];

        // act
        Stream result = await CASCStorage.OpenFileCoreAsync(
            entriesByPath,
            prefetchedFiles,
            (key, token) =>
            {
                calls.Add((key, token));
                return Task.FromResult<Stream?>(contents);
            },
            "mods/a/two.xml",
            cancellationTokenSource.Token);

        // assert
        result.Should().BeSameAs(contents);
        calls.Should().ContainSingle();
        calls[0].Key.Should().Be(CreateKey(2));
        calls[0].Token.Should().Be(cancellationTokenSource.Token);
    }

    [TestMethod]
    [DataRow("MODS/A/ONE.XML")]
    [DataRow("mods\\a\\one.xml")]
    [DataRow("/mods//a/one.xml/")]
    public async Task OpenFileCoreAsync_PathWithOtherCaseOrSeparators_OpensFile(string path)
    {
        // arrange
        Dictionary<string, MNDXEntry> entriesByPath = CASCStorage.CreateEntriesByPath([CreateEntry("mods/a/one.xml", 1)]);
        using PrefetchedFiles prefetchedFiles = new();
        using MemoryStream contents = new();

        // act
        Stream result = await CASCStorage.OpenFileCoreAsync(entriesByPath, prefetchedFiles, (_, _) => Task.FromResult<Stream?>(contents), path, TestContext.CancellationToken);

        // assert
        result.Should().BeSameAs(contents);
    }

    [TestMethod]
    [DataRow("mods/a/missing.xml")]
    [DataRow("mods/a")]
    [DataRow("")]
    public async Task OpenFileCoreAsync_PathNotInStorage_ThrowsFileNotFoundExceptionWithoutOpening(string path)
    {
        // arrange
        Dictionary<string, MNDXEntry> entriesByPath = CASCStorage.CreateEntriesByPath([CreateEntry("mods/a/one.xml", 1)]);
        using PrefetchedFiles prefetchedFiles = new();
        bool isOpened = false;

        // act
        Func<Task> act = () => CASCStorage.OpenFileCoreAsync(
            entriesByPath,
            prefetchedFiles,
            (_, _) =>
            {
                isOpened = true;
                return Task.FromResult<Stream?>(null);
            },
            path,
            TestContext.CancellationToken);

        // assert
        (await act.Should().ThrowAsync<FileNotFoundException>()).Which.FileName.Should().Be(path);
        isOpened.Should().BeFalse();
    }

    [TestMethod]
    public async Task OpenFileCoreAsync_ContentKeyCannotBeOpened_ThrowsFileNotFoundException()
    {
        // arrange
        Dictionary<string, MNDXEntry> entriesByPath = CASCStorage.CreateEntriesByPath([CreateEntry("mods/a/one.xml", 1)]);
        using PrefetchedFiles prefetchedFiles = new();

        // act
        Func<Task> act = () => CASCStorage.OpenFileCoreAsync(entriesByPath, prefetchedFiles, (_, _) => Task.FromResult<Stream?>(null), "mods/a/one.xml", TestContext.CancellationToken);

        // assert
        await act.Should().ThrowAsync<FileNotFoundException>().WithMessage("Could not read the file from the CASC storage: mods/a/one.xml");
    }

    [TestMethod]
    public async Task OpenFileCoreAsync_PrefetchedFile_ReturnsItOnceThenOpensFile()
    {
        // arrange
        Dictionary<string, MNDXEntry> entriesByPath = CASCStorage.CreateEntriesByPath([CreateEntry("mods/a/one.xml", 1)]);
        using PrefetchedFiles prefetchedFiles = new();
        using MemoryStream prefetched = new();
        using MemoryStream opened = new();
        prefetchedFiles.TryAdd("mods/a/one.xml", prefetched).Should().BeTrue();

        int openCount = 0;
        Task<Stream?> OpenCKeyAsync(FullKey key, CancellationToken token)
        {
            openCount++;
            return Task.FromResult<Stream?>(opened);
        }

        // act
        Stream first = await CASCStorage.OpenFileCoreAsync(entriesByPath, prefetchedFiles, OpenCKeyAsync, "MODS\\A\\ONE.XML", TestContext.CancellationToken);
        int openCountAfterFirst = openCount;
        Stream second = await CASCStorage.OpenFileCoreAsync(entriesByPath, prefetchedFiles, OpenCKeyAsync, "mods/a/one.xml", TestContext.CancellationToken);

        // assert
        first.Should().BeSameAs(prefetched);
        openCountAfterFirst.Should().Be(0);
        second.Should().BeSameAs(opened);
        openCount.Should().Be(1);
    }

    [TestMethod]
    public async Task OpenFileCoreAsync_PrefetchedDownloadFailed_ThrowsThatErrorWithoutOpening()
    {
        // arrange
        Dictionary<string, MNDXEntry> entriesByPath = CASCStorage.CreateEntriesByPath([CreateEntry("mods/a/one.xml", 1)]);
        using PrefetchedFiles prefetchedFiles = new();
        prefetchedFiles.AddFailure("mods/a/one.xml", new HttpRequestException("all servers failed"));
        bool isOpened = false;

        // act
        Func<Task> act = () => CASCStorage.OpenFileCoreAsync(
            entriesByPath,
            prefetchedFiles,
            (_, _) =>
            {
                isOpened = true;
                return Task.FromResult<Stream?>(null);
            },
            "mods/a/one.xml",
            TestContext.CancellationToken);

        // assert
        await act.Should().ThrowAsync<HttpRequestException>().WithMessage("all servers failed");
        isOpened.Should().BeFalse();
    }

    [TestMethod]
    public async Task OpenFileCoreAsync_OpeningThrows_ExceptionIsThrown()
    {
        // arrange
        Dictionary<string, MNDXEntry> entriesByPath = CASCStorage.CreateEntriesByPath([CreateEntry("mods/a/one.xml", 1)]);
        using PrefetchedFiles prefetchedFiles = new();
        using CancellationTokenSource cancellationTokenSource = new();
        await cancellationTokenSource.CancelAsync();

        // act
        Func<Task> act = () => CASCStorage.OpenFileCoreAsync(
            entriesByPath,
            prefetchedFiles,
            (_, token) => Task.FromCanceled<Stream?>(token),
            "mods/a/one.xml",
            cancellationTokenSource.Token);

        // assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [TestMethod]
    public void PrefetchCore_NotCanceled_KeepsFilesUntilScopeIsDisposed()
    {
        // arrange
        Dictionary<string, MNDXEntry> entriesByPath = CASCStorage.CreateEntriesByPath([CreateEntry("mods/a/one.xml", 1), CreateEntry("mods/a/two.xml", 2)]);
        using PrefetchedFiles prefetchedFiles = new();
        using MemoryStream one = new();
        using MemoryStream two = new();

        // act
        IDisposable? scope = CASCStorage.PrefetchCore(
            entriesByPath,
            prefetchedFiles,
            (key, _) => Task.FromResult<Stream?>(key == CreateKey(1) ? one : two),
            ["mods/a/one.xml", "MODS\\A\\TWO.XML", "mods/a/missing.xml"],
            1,
            TestContext.CancellationToken);

        bool keptBeforeDispose = prefetchedFiles.Contains("mods/a/one.xml") && prefetchedFiles.Contains("mods/a/two.xml");
        scope?.Dispose();

        // assert
        scope.Should().NotBeNull();
        keptBeforeDispose.Should().BeTrue();
        prefetchedFiles.Contains("mods/a/one.xml").Should().BeFalse();
        prefetchedFiles.Contains("mods/a/two.xml").Should().BeFalse();
    }

    [TestMethod]
    public void PrefetchCore_CanceledAfterAFileWasDownloaded_ThrowsAndReleasesTheDownloadedFile()
    {
        // arrange
        Dictionary<string, MNDXEntry> entriesByPath = CASCStorage.CreateEntriesByPath([CreateEntry("mods/a/one.xml", 1), CreateEntry("mods/a/two.xml", 2)]);
        using PrefetchedFiles prefetchedFiles = new();
        using CancellationTokenSource cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(TestContext.CancellationToken);
        using MemoryStream one = new();
        List<FullKey> openedKeys = [];

        // one at a time, so the second file is only started after the cancel
        Task<Stream?> OpenCKeyAsync(FullKey key, CancellationToken token)
        {
            openedKeys.Add(key);
            cancellationTokenSource.Cancel();

            return Task.FromResult<Stream?>(one);
        }

        // act
        Action act = () => CASCStorage.PrefetchCore(entriesByPath, prefetchedFiles, OpenCKeyAsync, ["mods/a/one.xml", "mods/a/two.xml"], 1, cancellationTokenSource.Token);

        // assert
        act.Should().Throw<OperationCanceledException>();
        openedKeys.Should().ContainSingle().Which.Should().Be(CreateKey(1));
        prefetchedFiles.Contains("mods/a/one.xml").Should().BeFalse();
        one.CanRead.Should().BeFalse("the downloaded file is released, which disposes it");
    }

    [TestMethod]
    public void PrefetchCore_DownloadThrowsForTheCancel_IsNotKeptAsAFailedDownload()
    {
        // arrange
        Dictionary<string, MNDXEntry> entriesByPath = CASCStorage.CreateEntriesByPath([CreateEntry("mods/a/one.xml", 1)]);
        using PrefetchedFiles prefetchedFiles = new();
        using CancellationTokenSource cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(TestContext.CancellationToken);

        // the cancel stops the download in progress
        Task<Stream?> OpenCKeyAsync(FullKey key, CancellationToken token)
        {
            cancellationTokenSource.Cancel();

            return Task.FromCanceled<Stream?>(token);
        }

        // act
        Action act = () => CASCStorage.PrefetchCore(entriesByPath, prefetchedFiles, OpenCKeyAsync, ["mods/a/one.xml"], 1, cancellationTokenSource.Token);

        // assert
        act.Should().Throw<OperationCanceledException>();
        prefetchedFiles.Contains("mods/a/one.xml").Should().BeFalse();
    }

    [TestMethod]
    public void PrefetchCore_DownloadTimesOutWithoutACancel_IsKeptAsAFailedDownload()
    {
        // arrange
        Dictionary<string, MNDXEntry> entriesByPath = CASCStorage.CreateEntriesByPath([CreateEntry("mods/a/one.xml", 1)]);
        using PrefetchedFiles prefetchedFiles = new();

        // an HttpClient timeout throws a TaskCanceledException, which is a failed download, not a cancel
        static Task<Stream?> OpenCKeyAsync(FullKey key, CancellationToken token) => Task.FromException<Stream?>(new TaskCanceledException("timed out"));

        // act
        using IDisposable? scope = CASCStorage.PrefetchCore(entriesByPath, prefetchedFiles, OpenCKeyAsync, ["mods/a/one.xml"], 1, TestContext.CancellationToken);
        Action read = () => prefetchedFiles.TryTake("mods/a/one.xml", out _);

        // assert
        scope.Should().NotBeNull();
        read.Should().Throw<TaskCanceledException>().WithMessage("timed out");
    }

    [TestMethod]
    public void PrefetchCore_AlreadyCanceled_ThrowsWithoutDownloading()
    {
        // arrange
        Dictionary<string, MNDXEntry> entriesByPath = CASCStorage.CreateEntriesByPath([CreateEntry("mods/a/one.xml", 1)]);
        using PrefetchedFiles prefetchedFiles = new();
        using CancellationTokenSource cancellationTokenSource = new();
        cancellationTokenSource.Cancel();
        bool isOpened = false;

        // act
        Action act = () => CASCStorage.PrefetchCore(
            entriesByPath,
            prefetchedFiles,
            (_, _) =>
            {
                isOpened = true;
                return Task.FromResult<Stream?>(null);
            },
            ["mods/a/one.xml"],
            1,
            cancellationTokenSource.Token);

        // assert
        act.Should().Throw<OperationCanceledException>();
        isOpened.Should().BeFalse();
    }

    // a key whose first byte is the id, so the keys sort by id
    private static FullKey CreateKey(byte id)
    {
        byte[] bytes = new byte[FullKey.CASC_FULL_KEY_SIZE];
        bytes[0] = id;
        bytes[^1] = 0xAB;

        return FullKey.FromByteArray(bytes);
    }

    private static MNDXEntry CreateEntry(string path, byte keyId) => new() { Path = path, Key = CreateKey(keyId) };

    // an encoding file with one 1 KB page of content key entries, each with one encoded key, and no encoded key spec pages
    private static EncodingHandler CreateEncodingHandler(params (FullKey CKey, uint ContentSize)[] entries)
    {
        const int pageSize = 1024;

        // the entries of a page are found by a binary search, so they are in key order
        (FullKey CKey, uint ContentSize)[] sortedEntries = [.. entries.Order(Comparer<(FullKey CKey, uint ContentSize)>.Create((x, y) => x.CKey.CompareTo(y.CKey)))];

        using MemoryStream stream = new();
        using BinaryWriter writer = new(stream);

        // header
        writer.Write("EN"u8);
        writer.Write((byte)1); // version
        writer.Write((byte)FullKey.CASC_FULL_KEY_SIZE); // content key size
        writer.Write((byte)FullKey.CASC_FULL_KEY_SIZE); // encoded key size
        WriteUInt16BigEndian(writer, pageSize / 1024); // content key page size, in KB
        WriteUInt16BigEndian(writer, pageSize / 1024); // encoded key spec page size, in KB
        WriteUInt32BigEndian(writer, 1); // content key page count
        WriteUInt32BigEndian(writer, 0); // encoded key spec page count
        writer.Write((byte)0); // unknown
        WriteUInt32BigEndian(writer, 0); // encoded key spec block size

        // content key page header: the first key, then the page's MD5, which is not checked
        writer.Write((ReadOnlySpan<byte>)sortedEntries[0].CKey);
        writer.Write(new byte[16]);

        // content key page: key count (1 byte), content size (40-bit big endian), content key, encoded keys; zeros after the last entry end the page
        byte[] page = new byte[pageSize];
        int offset = 0;

        foreach ((FullKey cKey, uint contentSize) in sortedEntries)
        {
            page[offset++] = 1;
            page[offset++] = 0; // high byte of the 40-bit size
            BinaryPrimitives.WriteUInt32BigEndian(page.AsSpan(offset), contentSize);
            offset += sizeof(uint);
            ((ReadOnlySpan<byte>)cKey).CopyTo(page.AsSpan(offset));
            offset += FullKey.CASC_FULL_KEY_SIZE;
            ((ReadOnlySpan<byte>)cKey).CopyTo(page.AsSpan(offset)); // the encoded key, not used here
            offset += FullKey.CASC_FULL_KEY_SIZE;
        }

        writer.Write(page);
        writer.Flush();

        stream.Position = 0;

        return new EncodingHandler(stream, leaveOpen: true);
    }

    private static void WriteUInt16BigEndian(BinaryWriter writer, ushort value)
    {
        Span<byte> buffer = stackalloc byte[sizeof(ushort)];
        BinaryPrimitives.WriteUInt16BigEndian(buffer, value);
        writer.Write(buffer);
    }

    private static void WriteUInt32BigEndian(BinaryWriter writer, uint value)
    {
        Span<byte> buffer = stackalloc byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32BigEndian(buffer, value);
        writer.Write(buffer);
    }

    // a file where the cache keeps a downloaded data file: data/<ab>/<cd>/<abcd…>
    private static string CreateCacheFile(string cacheDirectory, string key, int size, DateTime lastUsed)
    {
        string filePath = Path.Combine(cacheDirectory, "data", key[..2], key[2..4], key);
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        File.WriteAllBytes(filePath, new byte[size]);
        File.SetLastWriteTimeUtc(filePath, lastUsed);

        return filePath;
    }

    private static List<MNDXEntry> CreateEntries(params string[] paths) => [.. paths.Select(path => new MNDXEntry { Path = path })];

    private static IEnumerable<string> GetFullNames(CASCFolder folder)
    {
        foreach (CASCFile file in folder.Files.Values)
            yield return file.FullName;

        foreach (CASCFolder subfolder in folder.Folders.Values)
        {
            foreach (string fullName in GetFullNames(subfolder))
                yield return fullName;
        }
    }
}
