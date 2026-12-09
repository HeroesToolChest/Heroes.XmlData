namespace Heroes.StormData.Cache.Elements.AbilLinks.Tests;

[TestClass]
public sealed class LayeredAbilLinkCacheTests
{
    private readonly AbilLinkCache _baseAbilLinkCache = new();
    private readonly AbilLinkCache _mapAbilLinkCache = new();
    private readonly AbilLinkCache _customAbilLinkCache = new();
    private readonly LayeredAbilLinkCache _layeredAbilLinkCache;

    public LayeredAbilLinkCacheTests()
    {
        _layeredAbilLinkCache = new LayeredAbilLinkCache(_baseAbilLinkCache, _mapAbilLinkCache, _customAbilLinkCache);
    }

    [TestMethod]
    public void GetAbilLinkIds_NothingAdded_ReturnsEmpty()
    {
        // arrange
        _layeredAbilLinkCache.Rebuild();

        // act
        List<string> ids = _layeredAbilLinkCache.GetAbilLinkIds();

        // assert
        ids.Should().BeEmpty();
    }

    [TestMethod]
    public void GetAbilLinkIds_IdsAddedNotRebuilt_ReturnsEmpty()
    {
        // arrange - the indexes are only worked out by Rebuild
        _baseAbilLinkCache.AddId("attack");

        // act
        List<string> ids = _layeredAbilLinkCache.GetAbilLinkIds();

        // assert
        ids.Should().BeEmpty();
        _layeredAbilLinkCache.TryGetAbilLink("attack", out _).Should().BeFalse();
        _layeredAbilLinkCache.TryGetAbilLinkId(0, out _).Should().BeFalse();
    }

    [TestMethod]
    public void GetAbilLinkIds_IdsAdded_ReturnsIdsInIndexOrder()
    {
        // arrange
        _baseAbilLinkCache.AddId("attack");
        _baseAbilLinkCache.AddId("move");
        _mapAbilLinkCache.AddId("MapAbility");
        _layeredAbilLinkCache.Rebuild();

        // act
        List<string> ids = _layeredAbilLinkCache.GetAbilLinkIds();

        // assert
        ids.Should().Equal("attack", "move", "MapAbility");
    }

    [TestMethod]
    public void GetAbilLinkIds_DefaultElementsAndIds_DefaultElementsTakeAnIndexWithNoId()
    {
        // arrange
        _baseAbilLinkCache.AddDefaultElement("CAbil");
        _baseAbilLinkCache.AddDefaultElement("CAbilEffectTarget");
        _baseAbilLinkCache.AddId("ReviveSelf");
        _baseAbilLinkCache.AddDefaultElement("CAbilEffectTarget");
        _baseAbilLinkCache.AddId("stop");
        _baseAbilLinkCache.AddId("ReviveSelf");
        _layeredAbilLinkCache.Rebuild();

        // act
        List<string> ids = _layeredAbilLinkCache.GetAbilLinkIds();

        // assert
        ids.Should().Equal(string.Empty, string.Empty, "ReviveSelf", "stop");
    }

    [TestMethod]
    public void GetAbilLinkIds_IdsInEveryCache_BaseThenMapThenCustomWithEachIdOnce()
    {
        // arrange
        _customAbilLinkCache.AddId("CustomAbility");
        _customAbilLinkCache.AddId("MapAbility");
        _mapAbilLinkCache.AddId("attack");
        _mapAbilLinkCache.AddId("MapAbility");
        _mapAbilLinkCache.AddDefaultElement("CAbil");
        _mapAbilLinkCache.AddDefaultElement("CAbilMap");
        _baseAbilLinkCache.AddDefaultElement("CAbil");
        _baseAbilLinkCache.AddId("attack");
        _baseAbilLinkCache.AddId("move");
        _layeredAbilLinkCache.Rebuild();

        // act
        List<string> ids = _layeredAbilLinkCache.GetAbilLinkIds(includeCustom: true);

        // assert
        ids.Should().Equal(string.Empty, "attack", "move", "MapAbility", string.Empty, "CustomAbility");
    }

    [TestMethod]
    public void GetAbilLinkIds_NotIncludeCustom_ReturnsBaseAndMapIdsOnly()
    {
        // arrange
        _customAbilLinkCache.AddId("CustomAbility");
        _customAbilLinkCache.AddId("MapAbility");
        _customAbilLinkCache.AddDefaultElement("CAbilCustom");
        _mapAbilLinkCache.AddId("MapAbility");
        _mapAbilLinkCache.AddDefaultElement("CAbilMap");
        _baseAbilLinkCache.AddDefaultElement("CAbil");
        _baseAbilLinkCache.AddId("attack");
        _layeredAbilLinkCache.Rebuild();

        // act
        List<string> ids = _layeredAbilLinkCache.GetAbilLinkIds(includeCustom: false);

        // assert - the custom MapAbility is already in the map cache, so it keeps the map's index
        ids.Should().Equal(string.Empty, "attack", "MapAbility", string.Empty);
        _layeredAbilLinkCache.GetAbilLinkIds(includeCustom: true).Should().Equal(string.Empty, "attack", "MapAbility", string.Empty, "CustomAbility", string.Empty);
    }

    [TestMethod]
    public void GetAbilLinkIds_NotIncludeCustomOnlyCustomIds_ReturnsEmpty()
    {
        // arrange
        _customAbilLinkCache.AddId("CustomAbility");
        _layeredAbilLinkCache.Rebuild();

        // act
        List<string> ids = _layeredAbilLinkCache.GetAbilLinkIds(includeCustom: false);

        // assert
        ids.Should().BeEmpty();
    }

    [TestMethod]
    public void GetAbilLinkIds_NotIncludeCustomNoCustomIds_ReturnsAllIds()
    {
        // arrange
        _baseAbilLinkCache.AddId("attack");
        _mapAbilLinkCache.AddId("MapAbility");
        _layeredAbilLinkCache.Rebuild();

        // act
        List<string> ids = _layeredAbilLinkCache.GetAbilLinkIds(includeCustom: false);

        // assert
        ids.Should().Equal("attack", "MapAbility");
    }

    [TestMethod]
    public void GetAbilLinkIds_NotIncludeCustomMapCacheClearedAndRebuilt_ReturnsBaseIdsOnly()
    {
        // arrange
        _baseAbilLinkCache.AddId("attack");
        _mapAbilLinkCache.AddId("MapAbility");
        _customAbilLinkCache.AddId("CustomAbility");
        _layeredAbilLinkCache.Rebuild();

        // act
        _mapAbilLinkCache.Clear();
        _layeredAbilLinkCache.Rebuild();

        // assert
        _layeredAbilLinkCache.GetAbilLinkIds(includeCustom: false).Should().Equal("attack");
    }

    [TestMethod]
    public void GetAbilLinkIds_ReturnedListIsChanged_DoesNotChangeTheNextOne()
    {
        // arrange
        _baseAbilLinkCache.AddId("attack");
        _layeredAbilLinkCache.Rebuild();

        List<string> ids = _layeredAbilLinkCache.GetAbilLinkIds();
        ids[0] = "changed";

        // act
        List<string> result = _layeredAbilLinkCache.GetAbilLinkIds();

        // assert
        result.Should().Equal("attack");
    }

    [TestMethod]
    public void GetAbilLinkIds_IdAddedAfterRebuild_ReturnsUpdatedIdsOnlyAfterNextRebuild()
    {
        // arrange
        _baseAbilLinkCache.AddId("attack");
        _layeredAbilLinkCache.Rebuild();

        // act
        _mapAbilLinkCache.AddId("MapAbility");

        // assert
        _layeredAbilLinkCache.GetAbilLinkIds().Should().Equal("attack");

        _layeredAbilLinkCache.Rebuild();
        _layeredAbilLinkCache.GetAbilLinkIds().Should().Equal("attack", "MapAbility");
    }

    [TestMethod]
    public void GetAbilLinkIds_MapCacheClearedAndRebuilt_ReturnsIdsWithoutMapIds()
    {
        // arrange
        _baseAbilLinkCache.AddId("attack");
        _mapAbilLinkCache.AddId("MapAbility");
        _customAbilLinkCache.AddId("CustomAbility");
        _layeredAbilLinkCache.Rebuild();

        // act
        _mapAbilLinkCache.Clear();
        _layeredAbilLinkCache.Rebuild();

        // assert
        _layeredAbilLinkCache.GetAbilLinkIds(includeCustom: true).Should().Equal("attack", "CustomAbility");
        _layeredAbilLinkCache.TryGetAbilLink("MapAbility", out _).Should().BeFalse();
    }

    [TestMethod]
    public void Rebuild_CalledTwiceWithNoChanges_ReturnsSameIds()
    {
        // arrange
        _baseAbilLinkCache.AddDefaultElement("CAbil");
        _baseAbilLinkCache.AddId("attack");
        _layeredAbilLinkCache.Rebuild();

        // act
        _layeredAbilLinkCache.Rebuild();

        // assert
        _layeredAbilLinkCache.GetAbilLinkIds().Should().Equal(string.Empty, "attack");
        _layeredAbilLinkCache.TryGetAbilLink("attack", out int abilLink).Should().BeTrue();
        abilLink.Should().Be(1);
    }

    [TestMethod]
    public void TryGetAbilLinkId_IndexHasId_ReturnsTrueAndId()
    {
        // arrange
        _baseAbilLinkCache.AddDefaultElement("CAbil");
        _baseAbilLinkCache.AddId("attack");
        _layeredAbilLinkCache.Rebuild();

        // act
        bool result = _layeredAbilLinkCache.TryGetAbilLinkId(1, out string? id);

        // assert
        result.Should().BeTrue();
        id.Should().Be("attack");
    }

    [TestMethod]
    [DataRow(int.MinValue)]
    [DataRow(-1)]
    [DataRow(0)]
    [DataRow(2)]
    [DataRow(int.MaxValue)]
    public void TryGetAbilLinkId_IndexHasNoId_ReturnsFalse(int abilLink)
    {
        // arrange
        _baseAbilLinkCache.AddDefaultElement("CAbil");
        _baseAbilLinkCache.AddId("attack");
        _layeredAbilLinkCache.Rebuild();

        // act
        bool result = _layeredAbilLinkCache.TryGetAbilLinkId(abilLink, out string? id);

        // assert
        result.Should().BeFalse();
        id.Should().BeNull();
    }

    [TestMethod]
    public void TryGetAbilLink_IdHasIndex_ReturnsTrueAndIndex()
    {
        // arrange
        _baseAbilLinkCache.AddDefaultElement("CAbil");
        _baseAbilLinkCache.AddId("attack");
        _mapAbilLinkCache.AddId("MapAbility");
        _layeredAbilLinkCache.Rebuild();

        // act
        bool result = _layeredAbilLinkCache.TryGetAbilLink("xMapAbilityx".AsSpan(1, 10), out int abilLink);

        // assert
        result.Should().BeTrue();
        abilLink.Should().Be(2);
    }

    [TestMethod]
    [DataRow("Attack")]
    [DataRow("CAbil")]
    [DataRow("")]
    public void TryGetAbilLink_IdHasNoIndex_ReturnsFalse(string id)
    {
        // arrange
        _baseAbilLinkCache.AddDefaultElement("CAbil");
        _baseAbilLinkCache.AddId("attack");
        _layeredAbilLinkCache.Rebuild();

        // act
        bool result = _layeredAbilLinkCache.TryGetAbilLink(id, out int abilLink);

        // assert
        result.Should().BeFalse();
        abilLink.Should().Be(0);
    }

    [TestMethod]
    public void AddId_EmptyId_IsNotGivenAnIndex()
    {
        // arrange - an empty id is how an index with no id (a default element) is stored
        _baseAbilLinkCache.AddId("attack");

        // act
        _baseAbilLinkCache.AddId(string.Empty);
        _layeredAbilLinkCache.Rebuild();

        // assert
        _baseAbilLinkCache.Entries.Should().Equal(new AbilLinkEntry("attack", false));
        _layeredAbilLinkCache.GetAbilLinkIds().Should().Equal("attack");
        _layeredAbilLinkCache.TryGetAbilLink(string.Empty, out _).Should().BeFalse();
    }
}
