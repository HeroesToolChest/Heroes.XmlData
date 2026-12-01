using TACTLib.Core.Product.MNDX;

namespace Heroes.StormData.CASC.Tests;

[TestClass]
public sealed class CASCStorageTests
{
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
