namespace Heroes.StormData.Tests;

[TestClass]
public sealed class StormCatalogTests
{
    private const string GameStringId = "Button/Name/AlarakDeadlyChargeActivate";
    private const string AssetStringId = "UI/HeroIcons/Alarak";
    private const string StormLayoutPath = "ui/layout/hero/herotalents.stormlayout";
    private const string AssetFilePath = "assets/textures/storm_ui_icon_abathur.dds";
    private const string ChargeDamageGameString = "deals <c val=\"#TooltipNumbers\"><d const=\"$AlarakChargeDamage\" precision=\"1\"/></c> damage";

    private readonly LayeredDataStorage _layeredDataStorage = new();
    private readonly StormCatalog _stormCatalog;

    public StormCatalogTests()
    {
        _stormCatalog = new StormCatalog(_layeredDataStorage);
    }

    [TestMethod]
    public void Constructor_NullLayeredDataStorage_ThrowsArgumentNullException()
    {
        // act
        Action act = () => _ = new StormCatalog(null!);

        // assert
        act.Should().Throw<ArgumentNullException>();
    }

    [TestMethod]
    public void GameStringExists_GameStringLoaded_ReturnsTrue()
    {
        // arrange
        AddGameString(StormModType.Base, GameStringId, "Deadly Charge");

        // act
        bool result = _stormCatalog.GameStringExists(GameStringId);

        // assert
        result.Should().BeTrue();
    }

    [TestMethod]
    public void GameStringExists_GameStringNotLoaded_ReturnsFalse()
    {
        // act
        bool result = _stormCatalog.GameStringExists(GameStringId);

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public void GameStringExists_EmptyId_ReturnsFalse()
    {
        // arrange
        AddGameString(StormModType.Base, GameStringId, "Deadly Charge");

        // act
        bool result = _stormCatalog.GameStringExists([]);

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public void TryGetGameString_GameStringLoaded_ReturnsTrueAndValue()
    {
        // arrange
        AddGameString(StormModType.Base, GameStringId, "Deadly Charge");

        // act
        bool result = _stormCatalog.TryGetGameString(GameStringId, out string? gameString);

        // assert
        result.Should().BeTrue();
        gameString.Should().Be("Deadly Charge");
    }

    [TestMethod]
    public void TryGetGameString_GameStringNotLoaded_ReturnsFalseAndNull()
    {
        // act
        bool result = _stormCatalog.TryGetGameString(GameStringId, out string? gameString);

        // assert
        result.Should().BeFalse();
        gameString.Should().BeNull();
    }

    [TestMethod]
    public void TryGetGameString_InBaseMapAndCustom_ReturnsCustomValue()
    {
        // arrange
        AddGameString(StormModType.Base, GameStringId, "base");
        AddGameString(StormModType.Map, GameStringId, "map");
        AddGameString(StormModType.Custom, GameStringId, "custom");

        // act
        bool result = _stormCatalog.TryGetGameString(GameStringId, out string? gameString);

        // assert
        result.Should().BeTrue();
        gameString.Should().Be("custom");
    }

    [TestMethod]
    public void TryGetGameString_IdAsSpanSlice_ReturnsValue()
    {
        // arrange - mirrors a lookup from a gamestring tag, where the id is a slice of the text
        AddGameString(StormModType.Base, GameStringId, "Deadly Charge");

        // act
        bool result = _stormCatalog.TryGetGameString($"<d ref=\"{GameStringId}\"/>".AsSpan(8, GameStringId.Length), out string? gameString);

        // assert
        result.Should().BeTrue();
        gameString.Should().Be("Deadly Charge");
    }

    [TestMethod]
    public void TryGetGameString_MapGameStringsCleared_ReturnsBaseValue()
    {
        // arrange - the catalog is a live view, so it reflects data that is removed after it was created
        AddGameString(StormModType.Base, GameStringId, "base");
        AddGameString(StormModType.Map, GameStringId, "map");

        _layeredDataStorage.ClearDataStorage(StormModType.Map);

        // act
        bool result = _stormCatalog.TryGetGameString(GameStringId, out string? gameString);

        // assert
        result.Should().BeTrue();
        gameString.Should().Be("base");
    }

    [TestMethod]
    public void GetGameString_GameStringLoaded_ReturnsValue()
    {
        // arrange
        AddGameString(StormModType.Base, GameStringId, "Deadly Charge");

        // act
        string gameString = _stormCatalog.GetGameString(GameStringId);

        // assert
        gameString.Should().Be("Deadly Charge");
    }

    [TestMethod]
    public void GetGameString_ValueIsEmpty_ReturnsEmpty()
    {
        // arrange
        AddGameString(StormModType.Base, GameStringId, string.Empty);

        // act
        string gameString = _stormCatalog.GetGameString(GameStringId);

        // assert
        gameString.Should().BeEmpty();
    }

    [TestMethod]
    public void GetGameString_GameStringNotLoaded_ThrowsKeyNotFoundExceptionWithId()
    {
        // act
        Action act = () => _stormCatalog.GetGameString(GameStringId);

        // assert
        act.Should().Throw<KeyNotFoundException>().WithMessage($"*{GameStringId}*");
    }

    [TestMethod]
    public void GetGameString_GameStringsCleared_ThrowsKeyNotFoundException()
    {
        // arrange
        AddGameString(StormModType.Base, GameStringId, "Deadly Charge");

        _layeredDataStorage.ClearGameStrings();

        // act
        Action act = () => _stormCatalog.GetGameString(GameStringId);

        // assert
        act.Should().Throw<KeyNotFoundException>();
    }

    [TestMethod]
    public void AssetStringExists_AssetStringLoaded_ReturnsTrue()
    {
        // arrange
        AddAssetString(StormModType.Base, AssetStringId, "Assets/Textures/storm_ui_icon_alarak.dds");

        // act
        bool result = _stormCatalog.AssetStringExists(AssetStringId);

        // assert
        result.Should().BeTrue();
    }

    [TestMethod]
    public void AssetStringExists_AssetStringNotLoaded_ReturnsFalse()
    {
        // act
        bool result = _stormCatalog.AssetStringExists(AssetStringId);

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public void AssetStringExists_EmptyId_ReturnsFalse()
    {
        // arrange
        AddAssetString(StormModType.Base, AssetStringId, "Assets/Textures/storm_ui_icon_alarak.dds");

        // act
        bool result = _stormCatalog.AssetStringExists([]);

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public void AssetStringExists_IdWithLeadingAt_ReturnsFalse()
    {
        // arrange - the id does not include the '@' used to reference it in XML
        AddAssetString(StormModType.Base, AssetStringId, "Assets/Textures/storm_ui_icon_alarak.dds");

        // act
        bool result = _stormCatalog.AssetStringExists($"@{AssetStringId}");

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public void AssetStringExists_OnlyAGameString_ReturnsFalse()
    {
        // arrange - asset strings and gamestrings are separate lookups
        AddGameString(StormModType.Base, AssetStringId, "Alarak");

        // act
        bool result = _stormCatalog.AssetStringExists(AssetStringId);

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public void TryGetAssetString_AssetStringLoaded_ReturnsTrueAndValue()
    {
        // arrange
        AddAssetString(StormModType.Base, AssetStringId, "Assets/Textures/storm_ui_icon_alarak.dds");

        // act
        bool result = _stormCatalog.TryGetAssetString(AssetStringId, out string? assetString);

        // assert
        result.Should().BeTrue();
        assetString.Should().Be("Assets/Textures/storm_ui_icon_alarak.dds");
    }

    [TestMethod]
    public void TryGetAssetString_AssetStringNotLoaded_ReturnsFalseAndNull()
    {
        // act
        bool result = _stormCatalog.TryGetAssetString(AssetStringId, out string? assetString);

        // assert
        result.Should().BeFalse();
        assetString.Should().BeNull();
    }

    [TestMethod]
    public void TryGetAssetString_InBaseMapAndCustom_ReturnsCustomValue()
    {
        // arrange
        AddAssetString(StormModType.Base, AssetStringId, "base.dds");
        AddAssetString(StormModType.Map, AssetStringId, "map.dds");
        AddAssetString(StormModType.Custom, AssetStringId, "custom.dds");

        // act
        bool result = _stormCatalog.TryGetAssetString(AssetStringId, out string? assetString);

        // assert
        result.Should().BeTrue();
        assetString.Should().Be("custom.dds");
    }

    [TestMethod]
    public void TryGetAssetString_IdAsSpanSliceWithoutLeadingAt_ReturnsValue()
    {
        // arrange - mirrors the XML lookup, where the leading '@' is sliced off the attribute value
        AddAssetString(StormModType.Base, AssetStringId, "Assets/Textures/storm_ui_icon_alarak.dds");

        // act
        bool result = _stormCatalog.TryGetAssetString($"@{AssetStringId}".AsSpan(1), out string? assetString);

        // assert
        result.Should().BeTrue();
        assetString.Should().Be("Assets/Textures/storm_ui_icon_alarak.dds");
    }

    [TestMethod]
    public void TryGetAssetString_MapDataCleared_ReturnsBaseValue()
    {
        // arrange - the catalog is a live view, so it reflects data that is removed after it was created
        AddAssetString(StormModType.Base, AssetStringId, "base.dds");
        AddAssetString(StormModType.Map, AssetStringId, "map.dds");

        _layeredDataStorage.ClearDataStorage(StormModType.Map);

        // act
        bool result = _stormCatalog.TryGetAssetString(AssetStringId, out string? assetString);

        // assert
        result.Should().BeTrue();
        assetString.Should().Be("base.dds");
    }

    [TestMethod]
    public void TryGetAssetString_GameStringsCleared_StillReturnsValue()
    {
        // arrange - clearing the gamestrings (such as when changing the locale) does not remove the asset strings
        AddAssetString(StormModType.Base, AssetStringId, "Assets/Textures/storm_ui_icon_alarak.dds");

        _layeredDataStorage.ClearGameStrings();

        // act
        bool result = _stormCatalog.TryGetAssetString(AssetStringId, out string? assetString);

        // assert
        result.Should().BeTrue();
        assetString.Should().Be("Assets/Textures/storm_ui_icon_alarak.dds");
    }

    [TestMethod]
    public void GetAssetString_AssetStringLoaded_ReturnsValue()
    {
        // arrange
        AddAssetString(StormModType.Base, AssetStringId, "Assets/Textures/storm_ui_icon_alarak.dds");

        // act
        string assetString = _stormCatalog.GetAssetString(AssetStringId);

        // assert
        assetString.Should().Be("Assets/Textures/storm_ui_icon_alarak.dds");
    }

    [TestMethod]
    public void GetAssetString_ValueIsEmpty_ReturnsEmpty()
    {
        // arrange
        AddAssetString(StormModType.Base, AssetStringId, string.Empty);

        // act
        string assetString = _stormCatalog.GetAssetString(AssetStringId);

        // assert
        assetString.Should().BeEmpty();
    }

    [TestMethod]
    public void GetAssetString_AssetStringNotLoaded_ThrowsKeyNotFoundExceptionWithId()
    {
        // act
        Action act = () => _stormCatalog.GetAssetString(AssetStringId);

        // assert
        act.Should().Throw<KeyNotFoundException>().WithMessage($"*{AssetStringId}*");
    }

    [TestMethod]
    public void StormLayoutFileExists_FileLoaded_ReturnsTrue()
    {
        // arrange
        AddStormLayoutFile(StormModType.Base, StormLayoutPath);

        // act
        bool result = _stormCatalog.StormLayoutFileExists(StormLayoutPath);

        // assert
        result.Should().BeTrue();
    }

    [TestMethod]
    public void StormLayoutFileExists_FileNotLoaded_ReturnsFalse()
    {
        // act
        bool result = _stormCatalog.StormLayoutFileExists(StormLayoutPath);

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public void StormLayoutFileExists_EmptyPath_ReturnsFalse()
    {
        // arrange
        AddStormLayoutFile(StormModType.Base, StormLayoutPath);

        // act
        bool result = _stormCatalog.StormLayoutFileExists([]);

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    [DataRow("UI/Layout/Hero/HeroTalents.StormLayout")]
    [DataRow(@"ui\layout\hero\herotalents.stormlayout")]
    [DataRow("ui/layout/hero/herotalents.stormlayout")]
    public void StormLayoutFileExists_PathWithDifferentCasingOrSeparators_ReturnsTrue(string relativePath)
    {
        // arrange
        AddStormLayoutFile(StormModType.Base, StormLayoutPath);

        // act
        bool result = _stormCatalog.StormLayoutFileExists(relativePath);

        // assert
        result.Should().BeTrue();
    }

    [TestMethod]
    public void StormLayoutFileExists_OnlyAnAssetFileWithSamePath_ReturnsFalse()
    {
        // arrange - layout files and asset files are separate lookups
        _layeredDataStorage.GetDataStorage(StormModType.Base).FileCache.AssetFilesByRelativePath.Dictionary[PathNormalizer.NormalizePath(StormLayoutPath)] = StormFileHelper.CreateStormFile();

        // act
        bool result = _stormCatalog.StormLayoutFileExists(StormLayoutPath);

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public void TryGetStormLayoutFile_FileLoaded_ReturnsTrueAndFile()
    {
        // arrange
        StormFile expected = AddStormLayoutFile(StormModType.Base, StormLayoutPath);

        // act
        bool result = _stormCatalog.TryGetStormLayoutFile(StormLayoutPath, out StormFile? stormFile);

        // assert
        result.Should().BeTrue();
        stormFile.Should().BeSameAs(expected);
    }

    [TestMethod]
    public void TryGetStormLayoutFile_FileNotLoaded_ReturnsFalseAndNull()
    {
        // act
        bool result = _stormCatalog.TryGetStormLayoutFile(StormLayoutPath, out StormFile? stormFile);

        // assert
        result.Should().BeFalse();
        stormFile.Should().BeNull();
    }

    [TestMethod]
    public void TryGetStormLayoutFile_InBaseMapAndCustom_ReturnsCustomFile()
    {
        // arrange
        AddStormLayoutFile(StormModType.Base, StormLayoutPath);
        AddStormLayoutFile(StormModType.Map, StormLayoutPath);
        StormFile expected = AddStormLayoutFile(StormModType.Custom, StormLayoutPath);

        // act
        bool result = _stormCatalog.TryGetStormLayoutFile(StormLayoutPath, out StormFile? stormFile);

        // assert
        result.Should().BeTrue();
        stormFile.Should().BeSameAs(expected);
    }

    [TestMethod]
    public void TryGetStormLayoutFile_MapDataCleared_ReturnsBaseFile()
    {
        // arrange - the catalog is a live view, so it reflects data that is removed after it was created
        StormFile expected = AddStormLayoutFile(StormModType.Base, StormLayoutPath);
        AddStormLayoutFile(StormModType.Map, StormLayoutPath);

        _layeredDataStorage.ClearDataStorage(StormModType.Map);

        // act
        bool result = _stormCatalog.TryGetStormLayoutFile(StormLayoutPath, out StormFile? stormFile);

        // assert
        result.Should().BeTrue();
        stormFile.Should().BeSameAs(expected);
    }

    [TestMethod]
    public void GetStormLayoutFile_FileLoaded_ReturnsFile()
    {
        // arrange
        StormFile expected = AddStormLayoutFile(StormModType.Base, StormLayoutPath);

        // act
        StormFile stormFile = _stormCatalog.GetStormLayoutFile(StormLayoutPath);

        // assert
        stormFile.Should().BeSameAs(expected);
    }

    [TestMethod]
    public void GetStormLayoutFile_FileNotLoaded_ThrowsKeyNotFoundExceptionWithPath()
    {
        // act
        Action act = () => _stormCatalog.GetStormLayoutFile(StormLayoutPath);

        // assert
        act.Should().Throw<KeyNotFoundException>().WithMessage($"*{StormLayoutPath}*");
    }

    [TestMethod]
    public void AssetFileExists_FileLoaded_ReturnsTrue()
    {
        // arrange
        AddAssetFile(StormModType.Base, AssetFilePath);

        // act
        bool result = _stormCatalog.AssetFileExists(AssetFilePath);

        // assert
        result.Should().BeTrue();
    }

    [TestMethod]
    public void AssetFileExists_FileNotLoaded_ReturnsFalse()
    {
        // act
        bool result = _stormCatalog.AssetFileExists(AssetFilePath);

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public void AssetFileExists_EmptyPath_ReturnsFalse()
    {
        // arrange
        AddAssetFile(StormModType.Base, AssetFilePath);

        // act
        bool result = _stormCatalog.AssetFileExists(ReadOnlySpan<char>.Empty);

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    [DataRow(@"Assets\Textures\storm_ui_icon_abathur.dds")]
    [DataRow("ASSETS/TEXTURES/STORM_UI_ICON_ABATHUR.DDS")]
    [DataRow("assets/textures/storm_ui_icon_abathur.dds")]
    public void AssetFileExists_PathWithDifferentCasingOrSeparators_ReturnsTrue(string relativePath)
    {
        // arrange - the XML and assets.txt files write the paths as Assets\Textures\...
        AddAssetFile(StormModType.Base, AssetFilePath);

        // act
        bool result = _stormCatalog.AssetFileExists(relativePath);

        // assert
        result.Should().BeTrue();
    }

    [TestMethod]
    public void AssetFileExists_OnlyAStormLayoutFileWithSamePath_ReturnsFalse()
    {
        // arrange - asset files and layout files are separate lookups
        AddStormLayoutFile(StormModType.Base, AssetFilePath);

        // act
        bool result = _stormCatalog.AssetFileExists(AssetFilePath);

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public void TryGetAssetFile_FileLoaded_ReturnsTrueAndFile()
    {
        // arrange
        StormFile expected = AddAssetFile(StormModType.Base, AssetFilePath);

        // act
        bool result = _stormCatalog.TryGetAssetFile(AssetFilePath, out StormFile? stormFile);

        // assert
        result.Should().BeTrue();
        stormFile.Should().BeSameAs(expected);
    }

    [TestMethod]
    public void TryGetAssetFile_FileNotLoaded_ReturnsFalseAndNull()
    {
        // act
        bool result = _stormCatalog.TryGetAssetFile(AssetFilePath, out StormFile? stormFile);

        // assert
        result.Should().BeFalse();
        stormFile.Should().BeNull();
    }

    [TestMethod]
    public void TryGetAssetFile_InBaseMapAndCustom_ReturnsCustomFile()
    {
        // arrange
        AddAssetFile(StormModType.Base, AssetFilePath);
        AddAssetFile(StormModType.Map, AssetFilePath);
        StormFile expected = AddAssetFile(StormModType.Custom, AssetFilePath);

        // act
        bool result = _stormCatalog.TryGetAssetFile(AssetFilePath, out StormFile? stormFile);

        // assert
        result.Should().BeTrue();
        stormFile.Should().BeSameAs(expected);
    }

    [TestMethod]
    public void TryGetAssetFile_MapDataCleared_ReturnsBaseFile()
    {
        // arrange - the catalog is a live view, so it reflects data that is removed after it was created
        StormFile expected = AddAssetFile(StormModType.Base, AssetFilePath);
        AddAssetFile(StormModType.Map, AssetFilePath);

        _layeredDataStorage.ClearDataStorage(StormModType.Map);

        // act
        bool result = _stormCatalog.TryGetAssetFile(AssetFilePath, out StormFile? stormFile);

        // assert
        result.Should().BeTrue();
        stormFile.Should().BeSameAs(expected);
    }

    [TestMethod]
    public void TryGetAssetFile_PathFromAssetString_ReturnsFile()
    {
        // arrange - an asset string's value is the path of its asset file
        StormFile expected = AddAssetFile(StormModType.Base, AssetFilePath);
        AddAssetString(StormModType.Base, AssetStringId, @"Assets\Textures\storm_ui_icon_abathur.dds");

        // act
        bool result = _stormCatalog.TryGetAssetFile(_stormCatalog.GetAssetString(AssetStringId), out StormFile? stormFile);

        // assert
        result.Should().BeTrue();
        stormFile.Should().BeSameAs(expected);
    }

    [TestMethod]
    public void GetAssetFile_FileLoaded_ReturnsFile()
    {
        // arrange
        StormFile expected = AddAssetFile(StormModType.Base, AssetFilePath);

        // act
        StormFile stormFile = _stormCatalog.GetAssetFile(AssetFilePath);

        // assert
        stormFile.Should().BeSameAs(expected);
    }

    [TestMethod]
    public void GetAssetFile_FileNotLoaded_ThrowsKeyNotFoundExceptionWithPath()
    {
        // act
        Action act = () => _stormCatalog.GetAssetFile(AssetFilePath);

        // assert
        act.Should().Throw<KeyNotFoundException>().WithMessage($"*{AssetFilePath}*");
    }

    [TestMethod]
    public void GameStringsLocale_NewCatalog_IsNull()
    {
        // assert
        _stormCatalog.GameStringsLocale.Should().BeNull();
    }

    [TestMethod]
    public void ParseGameString_NoDataTags_ReturnsTextUnchanged()
    {
        // act
        GameStringText gameStringText = _stormCatalog.ParseGameString("Deadly Charge");

        // assert
        gameStringText.RawText.Should().Be("Deadly Charge");
    }

    [TestMethod]
    public void ParseGameString_HasDataTag_ReplacesTagWithValue()
    {
        // arrange
        AddConst("$AlarakChargeDamage", "1.5");

        // act
        GameStringText gameStringText = _stormCatalog.ParseGameString(ChargeDamageGameString);

        // assert
        gameStringText.RawText.Should().Be("deals <c val=\"#TooltipNumbers\">1.5</c> damage");
    }

    [TestMethod]
    public void ParseGameString_NoLocaleAndNoGameStringsLoaded_UsesENUS()
    {
        // arrange
        AddConst("$AlarakChargeDamage", "1.5");

        // act
        GameStringText gameStringText = _stormCatalog.ParseGameString(ChargeDamageGameString);

        // assert
        gameStringText.GameStringLocale.Should().Be(StormLocale.ENUS);
        gameStringText.RawText.Should().Be("deals <c val=\"#TooltipNumbers\">1.5</c> damage");
    }

    [TestMethod]
    public void ParseGameString_NoLocale_UsesGameStringsLocale()
    {
        // arrange
        AddConst("$AlarakChargeDamage", "1.5");
        _stormCatalog.GameStringsLocale = StormLocale.DEDE;

        // act
        GameStringText gameStringText = _stormCatalog.ParseGameString(ChargeDamageGameString);

        // assert
        gameStringText.GameStringLocale.Should().Be(StormLocale.DEDE);
        gameStringText.RawText.Should().Be("deals <c val=\"#TooltipNumbers\">1,5</c> damage");
    }

    [TestMethod]
    public void ParseGameString_LocaleGiven_UsesItInsteadOfGameStringsLocale()
    {
        // arrange
        AddConst("$AlarakChargeDamage", "1.5");
        _stormCatalog.GameStringsLocale = StormLocale.DEDE;

        // act
        GameStringText gameStringText = _stormCatalog.ParseGameString(ChargeDamageGameString, StormLocale.ENUS);

        // assert
        gameStringText.GameStringLocale.Should().Be(StormLocale.ENUS);
        gameStringText.RawText.Should().Be("deals <c val=\"#TooltipNumbers\">1.5</c> damage");
    }

    [TestMethod]
    public void ParseGameString_UndefinedLocale_ThrowsArgumentOutOfRangeException()
    {
        // act
        Action act = () => _stormCatalog.ParseGameString("Deadly Charge", (StormLocale)999);

        // assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("locale");
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void ParseGameString_ExtractFontValues_PassedToGameStringText(bool extractFontValues)
    {
        // act
        GameStringText gameStringText = _stormCatalog.ParseGameString("Deadly Charge", extractFontValues: extractFontValues);

        // assert
        gameStringText.IsFontValuesExtracted.Should().Be(extractFontValues);
    }

    [TestMethod]
    public void ParseGameString_ExtractFontValuesWithoutLocale_UsesGameStringsLocale()
    {
        // arrange
        AddConst("$AlarakChargeDamage", "1.5");
        _stormCatalog.GameStringsLocale = StormLocale.DEDE;

        // act
        GameStringText gameStringText = _stormCatalog.ParseGameString(ChargeDamageGameString, true);

        // assert
        gameStringText.GameStringLocale.Should().Be(StormLocale.DEDE);
        gameStringText.IsFontValuesExtracted.Should().BeTrue();
        gameStringText.RawText.Should().Be("deals <c val=\"#TooltipNumbers\">1,5</c> damage");
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void ParseGameString_LocaleAndExtractFontValues_UsesBoth(bool extractFontValues)
    {
        // arrange
        AddConst("$AlarakChargeDamage", "1.5");
        _stormCatalog.GameStringsLocale = StormLocale.ENUS;

        // act
        GameStringText gameStringText = _stormCatalog.ParseGameString(ChargeDamageGameString, StormLocale.FRFR, extractFontValues);

        // assert
        gameStringText.GameStringLocale.Should().Be(StormLocale.FRFR);
        gameStringText.IsFontValuesExtracted.Should().Be(extractFontValues);
        gameStringText.RawText.Should().Be("deals <c val=\"#TooltipNumbers\">1,5</c> damage");
    }

    [TestMethod]
    public void ParseGameString_Locale_DoesNotExtractFontValues()
    {
        // act
        GameStringText gameStringText = _stormCatalog.ParseGameString("Deadly Charge", StormLocale.ENUS);

        // assert
        gameStringText.IsFontValuesExtracted.Should().BeFalse();
    }

    [TestMethod]
    public void ParseGameString_UndefinedLocaleWithExtractFontValues_ThrowsArgumentOutOfRangeException()
    {
        // act
        Action act = () => _stormCatalog.ParseGameString("Deadly Charge", (StormLocale)999, true);

        // assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("locale");
    }

    [TestMethod]
    public void ParseGameString_DataChangedAfterParse_ParsesWithCurrentData()
    {
        // arrange - the catalog is a live view, so a higher layer's value is used once it is loaded
        AddConst("$AlarakChargeDamage", "1.5");
        GameStringText before = _stormCatalog.ParseGameString(ChargeDamageGameString);

        AddConst("$AlarakChargeDamage", "2.5", StormModType.Map);

        // act
        GameStringText after = _stormCatalog.ParseGameString(ChargeDamageGameString);

        // assert
        before.RawText.Should().Be("deals <c val=\"#TooltipNumbers\">1.5</c> damage");
        after.RawText.Should().Be("deals <c val=\"#TooltipNumbers\">2.5</c> damage");
    }

    [TestMethod]
    public void TryGetParsedGameString_GameStringLoaded_ReturnsTrueAndParsedText()
    {
        // arrange
        AddConst("$AlarakChargeDamage", "1.5");
        AddGameString(StormModType.Base, GameStringId, ChargeDamageGameString);

        // act
        bool result = _stormCatalog.TryGetParsedGameString(GameStringId, out GameStringText? gameStringText);

        // assert
        result.Should().BeTrue();
        gameStringText!.RawText.Should().Be("deals <c val=\"#TooltipNumbers\">1.5</c> damage");
    }

    [TestMethod]
    public void TryGetParsedGameString_GameStringLoaded_UsesGameStringsLocale()
    {
        // arrange
        AddConst("$AlarakChargeDamage", "1.5");
        AddGameString(StormModType.Base, GameStringId, ChargeDamageGameString);
        _stormCatalog.GameStringsLocale = StormLocale.FRFR;

        // act
        bool result = _stormCatalog.TryGetParsedGameString(GameStringId, out GameStringText? gameStringText);

        // assert
        result.Should().BeTrue();
        gameStringText!.GameStringLocale.Should().Be(StormLocale.FRFR);
        gameStringText.RawText.Should().Be("deals <c val=\"#TooltipNumbers\">1,5</c> damage");
    }

    [TestMethod]
    public void TryGetParsedGameString_GameStringNotLoaded_ReturnsFalseAndNull()
    {
        // act
        bool result = _stormCatalog.TryGetParsedGameString(GameStringId, out GameStringText? gameStringText);

        // assert
        result.Should().BeFalse();
        gameStringText.Should().BeNull();
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void TryGetParsedGameString_ExtractFontValues_PassedToGameStringText(bool extractFontValues)
    {
        // arrange
        AddGameString(StormModType.Base, GameStringId, "Deadly Charge");

        // act
        bool result = _stormCatalog.TryGetParsedGameString(GameStringId, extractFontValues, out GameStringText? gameStringText);

        // assert
        result.Should().BeTrue();
        gameStringText!.IsFontValuesExtracted.Should().Be(extractFontValues);
    }

    [TestMethod]
    public void TryGetParsedGameString_NoExtractFontValues_DoesNotExtractFontValues()
    {
        // arrange
        AddGameString(StormModType.Base, GameStringId, "Deadly Charge");

        // act
        bool result = _stormCatalog.TryGetParsedGameString(GameStringId, out GameStringText? gameStringText);

        // assert
        result.Should().BeTrue();
        gameStringText!.IsFontValuesExtracted.Should().BeFalse();
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void TryGetParsedGameString_WithExtractFontValuesGameStringNotLoaded_ReturnsFalseAndNull(bool extractFontValues)
    {
        // act
        bool result = _stormCatalog.TryGetParsedGameString(GameStringId, extractFontValues, out GameStringText? gameStringText);

        // assert
        result.Should().BeFalse();
        gameStringText.Should().BeNull();
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void GetParsedGameString_ExtractFontValues_PassedToGameStringText(bool extractFontValues)
    {
        // arrange
        AddGameString(StormModType.Base, GameStringId, "Deadly Charge");

        // act
        GameStringText gameStringText = _stormCatalog.GetParsedGameString(GameStringId, extractFontValues);

        // assert
        gameStringText.IsFontValuesExtracted.Should().Be(extractFontValues);
    }

    [TestMethod]
    public void GetParsedGameString_GameStringLoaded_ReturnsParsedText()
    {
        // arrange
        AddConst("$AlarakChargeDamage", "1.5");
        AddGameString(StormModType.Base, GameStringId, ChargeDamageGameString);

        // act
        GameStringText gameStringText = _stormCatalog.GetParsedGameString(GameStringId);

        // assert
        gameStringText.RawText.Should().Be("deals <c val=\"#TooltipNumbers\">1.5</c> damage");
        gameStringText.IsFontValuesExtracted.Should().BeFalse();
    }

    [TestMethod]
    public void GetParsedGameString_GameStringNotLoaded_ThrowsKeyNotFoundExceptionWithId()
    {
        // act
        Action act = () => _stormCatalog.GetParsedGameString(GameStringId);

        // assert
        act.Should().Throw<KeyNotFoundException>().WithMessage($"*{GameStringId}*");
    }

    [TestMethod]
    public void TryGetCatalogName_ElementNameWithDeclaration_ReturnsTrueAndCatalogName()
    {
        // arrange
        AddBaseClassCatalogName(StormModType.Base, "CEffectDamage", "Effect");

        // act
        bool result = _stormCatalog.TryGetCatalogName("CEffectDamage", out string? catalogName);

        // assert
        result.Should().BeTrue();
        catalogName.Should().Be("Effect");
    }

    [TestMethod]
    public void TryGetCatalogName_ElementNameWithoutDeclaration_ReturnsFalse()
    {
        // arrange - the name must be as written in the XML, with the leading C
        AddBaseClassCatalogName(StormModType.Base, "CEffectDamage", "Effect");

        // act
        bool result = _stormCatalog.TryGetCatalogName("EffectDamage", out string? catalogName);

        // assert
        result.Should().BeFalse();
        catalogName.Should().BeNull();
    }

    [TestMethod]
    public void TryGetCatalogName_ElementNameStartingWithCWithoutDeclaration_ReturnsFalse()
    {
        // arrange - CCamera is stored as Camera, passing Camera has its first letter removed (amera), so it is not found
        AddBaseClassCatalogName(StormModType.Base, "CCamera", "Camera");

        // act
        bool result = _stormCatalog.TryGetCatalogName("Camera", out string? catalogName);

        // assert
        result.Should().BeFalse();
        catalogName.Should().BeNull();
    }

    [TestMethod]
    [DataRow("CEFFECTDAMAGE")]
    [DataRow("ceffectdamage")]
    public void TryGetCatalogName_ElementNameWithDifferentCasing_ReturnsCatalogName(string elementName)
    {
        // arrange
        AddBaseClassCatalogName(StormModType.Base, "CEffectDamage", "Effect");

        // act
        bool result = _stormCatalog.TryGetCatalogName(elementName, out string? catalogName);

        // assert
        result.Should().BeTrue();
        catalogName.Should().Be("Effect");
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("C")]
    public void TryGetCatalogName_EmptyOrOnlyDeclaration_ReturnsFalse(string elementName)
    {
        // arrange
        AddBaseClassCatalogName(StormModType.Base, "CEffectDamage", "Effect");

        // act
        bool result = _stormCatalog.TryGetCatalogName(elementName, out string? catalogName);

        // assert
        result.Should().BeFalse();
        catalogName.Should().BeNull();
    }

    [TestMethod]
    public void TryGetCatalogName_ElementNameNotLoaded_ReturnsFalse()
    {
        // act
        bool result = _stormCatalog.TryGetCatalogName("CEffectDamage", out string? catalogName);

        // assert
        result.Should().BeFalse();
        catalogName.Should().BeNull();
    }

    [TestMethod]
    public void TryGetCatalogName_InBaseAndCustom_ReturnsCustomCatalogName()
    {
        // arrange
        AddBaseClassCatalogName(StormModType.Base, "CEffectDamage", "Effect");
        AddBaseClassCatalogName(StormModType.Custom, "CEffectDamage", "EffectCustom");

        // act
        bool result = _stormCatalog.TryGetCatalogName("CEffectDamage", out string? catalogName);

        // assert
        result.Should().BeTrue();
        catalogName.Should().Be("EffectCustom");
    }

    [TestMethod]
    public void GetCatalogName_ElementNameLoaded_ReturnsCatalogName()
    {
        // arrange
        AddBaseClassCatalogName(StormModType.Base, "CEffectDamage", "Effect");

        // act
        string catalogName = _stormCatalog.GetCatalogName("CEffectDamage");

        // assert
        catalogName.Should().Be("Effect");
    }

    [TestMethod]
    public void GetCatalogName_ElementNameNotLoaded_ThrowsKeyNotFoundExceptionWithElementName()
    {
        // act
        Action act = () => _stormCatalog.GetCatalogName("CEffectDamage");

        // assert
        act.Should().Throw<KeyNotFoundException>().WithMessage("*CEffectDamage*");
    }

    [TestMethod]
    public void GetElementNames_CatalogLoaded_ReturnsElementNamesWithDeclarationSorted()
    {
        // arrange
        AddBaseClassCatalogName(StormModType.Base, "CEffectSet", "Effect");
        AddBaseClassCatalogName(StormModType.Base, "CEffectDamage", "Effect");
        AddBaseClassCatalogName(StormModType.Base, "CAbilEffectTarget", "Abil");

        // act
        IReadOnlyList<string> elementNames = _stormCatalog.GetElementNames("Effect");

        // assert
        elementNames.Should().Equal("CEffectDamage", "CEffectSet");
    }

    [TestMethod]
    public void GetElementNames_InMoreThanOneLayer_ReturnsUnionOnce()
    {
        // arrange
        AddBaseClassCatalogName(StormModType.Base, "CEffectDamage", "Effect");
        AddBaseClassCatalogName(StormModType.Map, "CEffectDamage", "Effect");
        AddBaseClassCatalogName(StormModType.Map, "CEffectSet", "Effect");
        AddBaseClassCatalogName(StormModType.Custom, "CEffectCreatePersistent", "Effect");

        // act
        IReadOnlyList<string> elementNames = _stormCatalog.GetElementNames("Effect");

        // assert
        elementNames.Should().Equal("CEffectCreatePersistent", "CEffectDamage", "CEffectSet");
    }

    [TestMethod]
    public void GetElementNames_CatalogNotLoaded_ReturnsEmpty()
    {
        // act
        IReadOnlyList<string> elementNames = _stormCatalog.GetElementNames("Effect");

        // assert
        elementNames.Should().BeEmpty();
    }

    [TestMethod]
    public void GetElementNames_ReturnedNames_EachFoundByTryGetCatalogName()
    {
        // arrange - the names are returned in the form that TryGetCatalogName takes
        AddBaseClassCatalogName(StormModType.Base, "CEffectDamage", "Effect");
        AddBaseClassCatalogName(StormModType.Base, "CEffectSet", "Effect");

        // act
        IReadOnlyList<string> elementNames = _stormCatalog.GetElementNames("Effect");

        // assert
        elementNames.Should().AllSatisfy(x => _stormCatalog.GetCatalogName(x).Should().Be("Effect"));
    }

    [TestMethod]
    public void ElementExists_ElementLoaded_ReturnsTrue()
    {
        // arrange
        AddMergeableElements();

        // act
        bool result = _stormCatalog.ElementExists("Effect", "ChildDamage");

        // assert
        result.Should().BeTrue();
    }

    [TestMethod]
    public void ElementExists_ElementNotLoaded_ReturnsFalse()
    {
        // arrange
        AddMergeableElements();

        // act
        bool result = _stormCatalog.ElementExists("Effect", "UnknownDamage");

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public void ElementExists_IdInOtherCatalog_ReturnsFalse()
    {
        // arrange
        AddMergeableElements();

        // act
        bool result = _stormCatalog.ElementExists("Abil", "ChildDamage");

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public void ElementExists_EmptyId_ReturnsFalse()
    {
        // arrange
        AddMergeableElements();

        // act
        bool result = _stormCatalog.ElementExists("Effect", []);

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public void ElementExists_CatalogNameWithDifferentCasingAndIdWithDifferentCasing_CatalogIsCaseInsensitiveAndIdIsNot()
    {
        // arrange
        AddMergeableElements();

        // act
        bool catalogResult = _stormCatalog.ElementExists("EFFECT", "ChildDamage");
        bool idResult = _stormCatalog.ElementExists("Effect", "childdamage");

        // assert
        catalogResult.Should().BeTrue();
        idResult.Should().BeFalse();
    }

    [TestMethod]
    public void TryGetElement_ElementHasParent_ReturnsElementWithParentValues()
    {
        // arrange
        AddMergeableElements();

        // act
        bool result = _stormCatalog.TryGetElement("Effect", "ChildDamage", out StormXmlElement? element);

        // assert
        result.Should().BeTrue();
        element!.Id.Should().Be("ChildDamage");
        element.Members.GetMember("Amount").Value.RawValue.Should().Be("120");
        element.Members.GetMember("Kind").Value.RawValue.Should().Be("Spell");
    }

    [TestMethod]
    public void TryGetElement_ElementInBaseAndMap_ReturnsMapValueMergedOverBase()
    {
        // arrange
        AddMergeableElements();
        _layeredDataStorage.GetDataStorage(StormModType.Map).AddElementWithId(
            XmlReaderHelper.GetStormXmlElement(
                """
                <CEffectDamage id="ChildDamage">
                  <Amount value="150" />
                </CEffectDamage>
                """),
            "Effect");

        // act
        bool result = _stormCatalog.TryGetElement("Effect", "ChildDamage", out StormXmlElement? element);

        // assert - the map's override leaves out the parent, which is kept, so the parent's values are still inherited
        result.Should().BeTrue();
        element!.Members.GetMember("Amount").Value.RawValue.Should().Be("150");
        element.Members.GetMember("Kind").Value.RawValue.Should().Be("Spell");
        element.Parent.Should().Be("ParentDamage");
    }

    [TestMethod]
    public void TryGetElement_OverriddenInSameLayerWithoutParent_KeepsParentValues()
    {
        // arrange - a later stormmod in the same layer (e.g. heroesdata.stormmod over core.stormmod) that leaves out the parent
        AddMergeableElements();
        _layeredDataStorage.GetDataStorage(StormModType.Base).AddElementWithId(
            XmlReaderHelper.GetStormXmlElement(
                """
                <CEffectDamage id="ChildDamage">
                  <Death value="Fire" />
                </CEffectDamage>
                """),
            "Effect");

        // act
        bool result = _stormCatalog.TryGetElement("Effect", "ChildDamage", out StormXmlElement? element);

        // assert
        result.Should().BeTrue();
        element!.Members.GetMember("Amount").Value.RawValue.Should().Be("120");
        element.Members.GetMember("Kind").Value.RawValue.Should().Be("Spell");
        element.Members.GetMember("Death").Value.RawValue.Should().Be("Fire");
    }

    [TestMethod]
    public void TryGetParsedGameString_ElementOverriddenWithoutParent_UsesParentValue()
    {
        // arrange - the tooltip's value only comes from the parent
        DataStorage dataStorage = _layeredDataStorage.GetDataStorage(StormModType.Base);
        dataStorage.AddBaseClassCatalogName(XmlReaderHelper.GetStormXmlElement("<CEffectDamage />"), "Effect");
        dataStorage.AddElementWithId(XmlReaderHelper.GetStormXmlElement("""<CEffectDamage id="ParentDamage"><Amount value="50" /></CEffectDamage>"""), "Effect");
        dataStorage.AddElementWithId(XmlReaderHelper.GetStormXmlElement("""<CEffectDamage id="ChildDamage" parent="ParentDamage" />"""), "Effect");

        _layeredDataStorage.GetDataStorage(StormModType.Map).AddElementWithId(
            XmlReaderHelper.GetStormXmlElement("""<CEffectDamage id="ChildDamage"><Death value="Fire" /></CEffectDamage>"""),
            "Effect");

        AddGameString(StormModType.Base, GameStringId, "Deals <d ref=\"Effect,ChildDamage,Amount\"/> damage");

        // act
        bool result = _stormCatalog.TryGetParsedGameString(GameStringId, out GameStringText? gameStringText);

        // assert
        result.Should().BeTrue();
        gameStringText!.RawText.Should().Be("Deals 50 damage");
    }

    [TestMethod]
    public void TryGetElement_ElementNotLoaded_ReturnsFalseAndNull()
    {
        // arrange
        AddMergeableElements();

        // act
        bool result = _stormCatalog.TryGetElement("Effect", "UnknownDamage", out StormXmlElement? element);

        // assert
        result.Should().BeFalse();
        element.Should().BeNull();
    }

    [TestMethod]
    public void TryGetElement_CalledTwice_ReturnsSameInstance()
    {
        // arrange
        AddMergeableElements();

        // act
        _stormCatalog.TryGetElement("Effect", "ChildDamage", out StormXmlElement? first);
        _stormCatalog.TryGetElement("Effect", "ChildDamage", out StormXmlElement? second);

        // assert
        first.Should().NotBeNull();
        second.Should().BeSameAs(first);
    }

    [TestMethod]
    public void TryGetElement_NotFoundThenAdded_ReturnsElement()
    {
        // arrange - the catalog is a live view, so an element that is loaded later is found
        AddMergeableElements();
        _stormCatalog.TryGetElement("Effect", "NewDamage", out _).Should().BeFalse();

        _layeredDataStorage.GetDataStorage(StormModType.Map).AddElementWithId(
            XmlReaderHelper.GetStormXmlElement("""<CEffectDamage id="NewDamage" parent="ParentDamage" />"""),
            "Effect");

        // act
        bool result = _stormCatalog.TryGetElement("Effect", "NewDamage", out StormXmlElement? element);

        // assert
        result.Should().BeTrue();
        element!.Members.GetMember("Kind").Value.RawValue.Should().Be("Spell");
    }

    [TestMethod]
    public void TryGetElement_MapDataCleared_ReturnsElementWithoutMapValues()
    {
        // arrange
        AddMergeableElements();
        _layeredDataStorage.GetDataStorage(StormModType.Map).AddElementWithId(
            XmlReaderHelper.GetStormXmlElement(
                """
                <CEffectDamage id="ChildDamage">
                  <Amount value="999" />
                </CEffectDamage>
                """),
            "Effect");

        _stormCatalog.TryGetElement("Effect", "ChildDamage", out StormXmlElement? before);

        _layeredDataStorage.ClearDataStorage(StormModType.Map);

        // act
        bool result = _stormCatalog.TryGetElement("Effect", "ChildDamage", out StormXmlElement? after);

        // assert
        before!.Members.GetMember("Amount").Value.RawValue.Should().Be("999");
        result.Should().BeTrue();
        after!.Members.GetMember("Amount").Value.RawValue.Should().Be("120");
    }

    [TestMethod]
    public void TryGetElement_IdAndCatalogNameAsSpanSlices_ReturnsSameInstanceAsStrings()
    {
        // arrange - mirrors a data reference, where the catalog name and id are slices of the text
        AddMergeableElements();
        ReadOnlySpan<char> dRef = "Effect,ChildDamage,Amount";

        // act
        _stormCatalog.TryGetElement("Effect", "ChildDamage", out StormXmlElement? fromStrings);
        _stormCatalog.TryGetElement(dRef[..6], dRef[7..18], out StormXmlElement? fromSlices);

        // assert
        fromStrings.Should().NotBeNull();
        fromSlices.Should().BeSameAs(fromStrings);
    }

    [TestMethod]
    public void GetElement_ElementLoaded_ReturnsMergedElement()
    {
        // arrange
        AddMergeableElements();

        // act
        StormXmlElement element = _stormCatalog.GetElement("Effect", "ChildDamage");

        // assert
        element.Members.GetMember("Amount").Value.RawValue.Should().Be("120");
        element.Members.GetMember("Kind").Value.RawValue.Should().Be("Spell");
    }

    [TestMethod]
    public void GetElement_ElementNotLoaded_ThrowsKeyNotFoundExceptionWithCatalogNameAndId()
    {
        // act
        Action act = () => _stormCatalog.GetElement("Effect", "UnknownDamage");

        // assert
        act.Should().Throw<KeyNotFoundException>().WithMessage("*Effect,UnknownDamage*");
    }

    [TestMethod]
    public void DefaultElementExists_DefaultElementLoaded_ReturnsTrue()
    {
        // arrange
        AddDefaultElement(StormModType.Base, "<CEffectDamage default=\"1\"><Death value=\"Normal\" /></CEffectDamage>");

        // act
        bool result = _stormCatalog.DefaultElementExists("CEffectDamage");

        // assert
        result.Should().BeTrue();
    }

    [TestMethod]
    [DataRow("EffectDamage")]
    [DataRow("")]
    [DataRow("C")]
    public void DefaultElementExists_ElementNameWithoutDeclarationOrEmpty_ReturnsFalse(string elementName)
    {
        // arrange
        AddDefaultElement(StormModType.Base, "<CEffectDamage default=\"1\"><Death value=\"Normal\" /></CEffectDamage>");

        // act
        bool result = _stormCatalog.DefaultElementExists(elementName);

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public void DefaultElementExists_DefaultElementNotLoaded_ReturnsFalse()
    {
        // act
        bool result = _stormCatalog.DefaultElementExists("CEffectDamage");

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    [DataRow("CEffectDamage")]
    [DataRow("ceffectdamage")]
    public void TryGetDefaultElement_DefaultElementLoaded_ReturnsTrueAndElement(string elementName)
    {
        // arrange
        AddDefaultElement(StormModType.Base, "<CEffectDamage default=\"1\"><Death value=\"Normal\" /></CEffectDamage>");

        // act
        bool result = _stormCatalog.TryGetDefaultElement(elementName, out StormXmlElement? element);

        // assert
        result.Should().BeTrue();
        element!.ElementNameWithDeclaration.Should().Be("CEffectDamage");
        element.Members.GetMember("Death").Value.RawValue.Should().Be("Normal");
    }

    [TestMethod]
    public void TryGetDefaultElement_InBaseAndMap_ReturnsMapValuesMergedOverBase()
    {
        // arrange
        AddDefaultElement(StormModType.Base, "<CEffectDamage default=\"1\"><Death value=\"Normal\" /><Kind value=\"Spell\" /></CEffectDamage>");
        AddDefaultElement(StormModType.Map, "<CEffectDamage default=\"1\"><Death value=\"Fire\" /></CEffectDamage>");

        // act
        bool result = _stormCatalog.TryGetDefaultElement("CEffectDamage", out StormXmlElement? element);

        // assert
        result.Should().BeTrue();
        element!.Members.GetMember("Death").Value.RawValue.Should().Be("Fire");
        element.Members.GetMember("Kind").Value.RawValue.Should().Be("Spell");
    }

    [TestMethod]
    public void TryGetDefaultElement_DefaultElementNotLoaded_ReturnsFalseAndNull()
    {
        // act
        bool result = _stormCatalog.TryGetDefaultElement("CEffectDamage", out StormXmlElement? element);

        // assert
        result.Should().BeFalse();
        element.Should().BeNull();
    }

    [TestMethod]
    public void TryGetDefaultElement_OnlyAnElementWithId_ReturnsFalse()
    {
        // arrange - an element with an id is not a default element
        AddMergeableElements();

        // act
        bool result = _stormCatalog.TryGetDefaultElement("CEffectDamage", out StormXmlElement? element);

        // assert
        result.Should().BeFalse();
        element.Should().BeNull();
    }

    [TestMethod]
    public void TryGetDefaultElement_ClassHasBaseClassDefault_IncludesBaseClassDefaults()
    {
        // arrange - CEffect is the Effect catalog's base class
        AddEffectDefaults();

        // act
        bool result = _stormCatalog.TryGetDefaultElement("CEffectDamage", out StormXmlElement? element);

        // assert - Chance and Marker come from CEffect, and CEffectDamage's own Chance overrides CEffect's
        result.Should().BeTrue();
        element!.ElementNameWithDeclaration.Should().Be("CEffectDamage");
        element.Members.GetMember("Kind").Value.RawValue.Should().Be("Basic");
        element.Members.GetMember("Chance").Value.RawValue.Should().Be("1");
        element.Members.GetMember("Marker").Value.RawValue.Should().Be("Damage");
    }

    [TestMethod]
    public void TryGetDefaultElement_IntermediateClassHasDefault_IncludesIntermediateDefaults()
    {
        // arrange - CValidatorUnitAbil derives from CValidatorUnit, which derives from CValidator, as in the game data
        DataStorage dataStorage = _layeredDataStorage.GetDataStorage(StormModType.Base);

        foreach (string xml in new[]
        {
            """<CValidator default="1"><ResultFailed value="Error" /></CValidator>""",
            """<CValidatorUnit default="1"><ResultNoUnit value="MustTargetUnit" /><WhichUnit Value="Target" /></CValidatorUnit>""",
            """<CValidatorUnitAbil default="1"><AbilClass value="CAbilUnknown" /></CValidatorUnitAbil>""",
        })
        {
            StormXmlElement classDefault = XmlReaderHelper.GetStormXmlElement(xml);
            dataStorage.AddBaseClassCatalogName(classDefault, "Validator");
            dataStorage.AddElementWithNoId(classDefault);
        }

        dataStorage.AddElementWithId(XmlReaderHelper.GetStormXmlElement("""<CValidatorUnitAbil id="CasterHasMountAbility" />"""), "Validator");

        // act
        StormXmlElement defaultElement = _stormCatalog.GetDefaultElement("CValidatorUnitAbil");
        StormXmlElement element = _stormCatalog.GetElement("Validator", "CasterHasMountAbility");

        // assert - the default element and an element of the class both have every class's defaults
        foreach (StormXmlElement result in new[] { defaultElement, element })
        {
            result.Members.GetMember("ResultFailed").Value.RawValue.Should().Be("Error");
            result.Members.GetMember("ResultNoUnit").Value.RawValue.Should().Be("MustTargetUnit");
            result.Members.GetMember("AbilClass").Value.RawValue.Should().Be("CAbilUnknown");
        }
    }

    [TestMethod]
    public void TryGetDefaultElement_BaseClass_ReturnsBaseClassDefault()
    {
        // arrange
        AddEffectDefaults();

        // act
        bool result = _stormCatalog.TryGetDefaultElement("CEffect", out StormXmlElement? element);

        // assert
        result.Should().BeTrue();
        element!.ElementNameWithDeclaration.Should().Be("CEffect");
        element.Members.ContainsMember("Kind").Should().BeFalse();
    }

    [TestMethod]
    public void TryGetDefaultElement_ClassHasNoDefaultButBaseClassDoes_ReturnsFalse()
    {
        // arrange - CEffectSet is an Effect class without a default element
        AddEffectDefaults();
        _layeredDataStorage.GetDataStorage(StormModType.Base).AddBaseClassCatalogName(XmlReaderHelper.GetStormXmlElement("<CEffectSet />"), "Effect");

        // act
        bool result = _stormCatalog.TryGetDefaultElement("CEffectSet", out StormXmlElement? element);
        bool exists = _stormCatalog.DefaultElementExists("CEffectSet");

        // assert
        result.Should().BeFalse();
        element.Should().BeNull();
        exists.Should().BeFalse();
    }

    [TestMethod]
    public void TryGetDefaultElement_SameDefaultsAsElementAtTopOfChain()
    {
        // arrange - an element with no parent is merged into its default element, so it has the same defaults
        AddEffectDefaults();
        _layeredDataStorage.GetDataStorage(StormModType.Base).AddElementWithId(XmlReaderHelper.GetStormXmlElement("""<CEffectDamage id="TopDamage"><Amount value="5" /></CEffectDamage>"""), "Effect");

        // act
        StormXmlElement defaultElement = _stormCatalog.GetDefaultElement("CEffectDamage");
        StormXmlElement element = _stormCatalog.GetElement("Effect", "TopDamage");

        // assert
        foreach (string member in new[] { "Chance", "Marker", "Kind" })
            element.Members.GetMember(member).Value.RawValue.Should().Be(defaultElement.Members.GetMember(member).Value.RawValue);
    }

    [TestMethod]
    public void TryGetDefaultElement_ClassHasBaseClassDefault_DoesNotModifyStoredElements()
    {
        // arrange
        AddEffectDefaults();
        ElementCache elementCache = _layeredDataStorage.GetDataStorage(StormModType.Base).ElementCache;

        // act
        _stormCatalog.TryGetDefaultElement("CEffectDamage", out _);

        // assert
        elementCache.StormXmlElementByClassElement.Dictionary["Effect"].Members.ContainsMember("Kind").Should().BeFalse();
        elementCache.StormXmlElementByClassElement.Dictionary["EffectDamage"].Members.ContainsMember("Marker").Should().BeFalse();
    }

    [TestMethod]
    [DataRow(StormModType.Base)]
    [DataRow(StormModType.Map)]
    [DataRow(StormModType.Custom)]
    public void DefaultElementExists_DefaultElementInAnyLayer_ReturnsTrue(StormModType stormModType)
    {
        // arrange
        AddDefaultElement(stormModType, "<CEffectDamage default=\"1\"><Death value=\"Normal\" /></CEffectDamage>");

        // act
        bool result = _stormCatalog.DefaultElementExists("CEffectDamage");

        // assert
        result.Should().BeTrue();
    }

    [TestMethod]
    public void GetDefaultElement_DefaultElementLoaded_ReturnsElement()
    {
        // arrange
        AddDefaultElement(StormModType.Base, "<CEffectDamage default=\"1\"><Death value=\"Normal\" /></CEffectDamage>");

        // act
        StormXmlElement element = _stormCatalog.GetDefaultElement("CEffectDamage");

        // assert
        element.Members.GetMember("Death").Value.RawValue.Should().Be("Normal");
    }

    [TestMethod]
    public void GetDefaultElement_DefaultElementNotLoaded_ThrowsKeyNotFoundExceptionWithElementName()
    {
        // act
        Action act = () => _stormCatalog.GetDefaultElement("CEffectDamage");

        // assert
        act.Should().Throw<KeyNotFoundException>().WithMessage("*CEffectDamage*");
    }

    [TestMethod]
    [DataRow("LifeMax")]
    [DataRow("LifeRegenRate")]
    public void TryGetScaling_FieldHasScaling_ReturnsValueAndFixedValue(string field)
    {
        // arrange
        AddMuradin();

        // act
        bool result = _stormCatalog.TryGetScaling("Unit", "HeroMuradin", field, out StormNumber scaling);

        // assert - 0.04 is 163.84 steps of 1/4096, stored as 164/4096
        result.Should().BeTrue();
        scaling.Value.Should().Be(0.04);
        scaling.FixedValue.Should().Be(0.0400390625);
    }

    [TestMethod]
    public void TryGetScaling_ScalingOf0045_FixedValueIsRoundedDown()
    {
        // arrange - 0.045 is 184.32 steps, so it is stored as 184/4096, below the written value
        AddMuradin(lifeScaling: "0.045000");

        // act
        bool result = _stormCatalog.TryGetScaling("Unit", "HeroMuradin", "LifeMax", out StormNumber scaling);

        // assert
        result.Should().BeTrue();
        scaling.Value.Should().Be(0.045);
        scaling.FixedValue.Should().Be(0.044921875);
    }

    [TestMethod]
    public void TryGetScaling_FieldHasNoScaling_ReturnsFalse()
    {
        // arrange
        AddMuradin();

        // act
        bool result = _stormCatalog.TryGetScaling("Unit", "HeroMuradin", "EnergyMax", out StormNumber scaling);

        // assert
        result.Should().BeFalse();
        scaling.Should().Be(default(StormNumber));
    }

    [TestMethod]
    public void TryGetScaling_ElementNotLoaded_ReturnsFalse()
    {
        // arrange - the scaling exists, but not the element its fields are resolved on
        AddMuradinScaling(StormModType.Base, "0.040000");

        // act
        bool result = _stormCatalog.TryGetScaling("Unit", "HeroMuradin", "LifeMax", out _);

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public void TryGetScaling_FieldWithIndexForSameValue_ReturnsScaling()
    {
        // arrange - the scaling's Field has no index, the field asked for does, both are the same value
        AddMuradin();

        // act
        bool result = _stormCatalog.TryGetScaling("Unit", "HeroMuradin", "LifeMax[0]", out StormNumber scaling);

        // assert
        result.Should().BeTrue();
        scaling.Value.Should().Be(0.04);
    }

    [TestMethod]
    public void TryGetScaling_ScalingInBaseAndMap_ReturnsMapScaling()
    {
        // arrange
        AddMuradin();
        AddMuradinScaling(StormModType.Map, "0.050000");

        // act
        bool result = _stormCatalog.TryGetScaling("Unit", "HeroMuradin", "LifeMax", out StormNumber scaling);

        // assert
        result.Should().BeTrue();
        scaling.Value.Should().Be(0.05);
        scaling.FixedValue.Should().Be(0.0500488281250);
    }

    [TestMethod]
    public void TryGetScaling_CatalogNameWithDifferentCasing_ReturnsScaling()
    {
        // arrange
        AddMuradin();

        // act
        bool result = _stormCatalog.TryGetScaling("UNIT", "HeroMuradin", "LifeMax", out StormNumber scaling);

        // assert
        result.Should().BeTrue();
        scaling.Value.Should().Be(0.04);
    }

    [TestMethod]
    public void TryGetScaling_SameScalingAsGameString_FormulaHasFixedValue()
    {
        // arrange - the gamestring's formula has the stored scaling, which must be the catalog's FixedValue
        AddMuradin();
        AddGameString(StormModType.Base, GameStringId, "<d ref=\"Unit,HeroMuradin,LifeMax\"/>");

        // act
        StormNumber scaling = _stormCatalog.GetScaling("Unit", "HeroMuradin", "LifeMax");
        string parsed = _stormCatalog.GetParsedGameString(GameStringId).RawText;

        // assert
        parsed.Should().Contain("formula=\"scaled(");
        parsed.Should().Contain($",{scaling.FixedValue.ToString(CultureInfo.InvariantCulture)})\"");
        parsed.Should().Contain($"~~{scaling.Value.ToString(CultureInfo.InvariantCulture)}~~");
    }

    [TestMethod]
    public void GetScaling_FieldHasScaling_ReturnsScaling()
    {
        // arrange
        AddMuradin();

        // act
        StormNumber scaling = _stormCatalog.GetScaling("Unit", "HeroMuradin", "LifeRegenRate");

        // assert
        scaling.Value.Should().Be(0.04);
        scaling.FixedValue.Should().Be(0.0400390625);
    }

    [TestMethod]
    public void GetScaling_FieldHasNoScaling_ThrowsKeyNotFoundExceptionWithReference()
    {
        // arrange
        AddMuradin();

        // act
        Action act = () => _stormCatalog.GetScaling("Unit", "HeroMuradin", "EnergyMax");

        // assert
        act.Should().Throw<KeyNotFoundException>().WithMessage("*Unit,HeroMuradin,EnergyMax*");
    }

    [TestMethod]
    public void StyleConstantExists_ConstantLoaded_ReturnsTrue()
    {
        // arrange
        AddStyleConstant(StormModType.Base, """<Constant name="ColorGray" val="a7a7a7" />""");

        // act
        bool result = _stormCatalog.StyleConstantExists("ColorGray");

        // assert
        result.Should().BeTrue();
    }

    [TestMethod]
    [DataRow("ColorWhite")]
    [DataRow("#ColorGray")]
    [DataRow("colorgray")]
    [DataRow("")]
    public void StyleConstantExists_NameNotFound_ReturnsFalse(string name)
    {
        // arrange - the name is without its #, and is case-sensitive
        AddStyleConstant(StormModType.Base, """<Constant name="ColorGray" val="a7a7a7" />""");

        // act
        bool result = _stormCatalog.StyleConstantExists(name);

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public void TryGetStyleConstant_ConstantLoaded_ReturnsConstant()
    {
        // arrange
        AddStyleConstant(StormModType.Base, """<Constant name="ColorGray" val="a7a7a7" />""");

        // act
        bool result = _stormCatalog.TryGetStyleConstant("ColorGray", out StormXmlStyleConstantElement? constant);

        // assert
        result.Should().BeTrue();
        constant!.Name.Should().Be("ColorGray");
        constant.Value.Should().Be("a7a7a7");
    }

    [TestMethod]
    public void TryGetStyleConstant_ConstantIsReference_ReturnsValueAsWritten()
    {
        // arrange
        AddStyleConstant(StormModType.Base, """<Constant name="ColorChatLobby" val="ffffff" />""");
        AddStyleConstant(StormModType.Base, """<Constant name="ColorInGameAll" val="#ColorChatLobby" />""");

        // act
        bool result = _stormCatalog.TryGetStyleConstant("ColorInGameAll", out StormXmlStyleConstantElement? constant);

        // assert
        result.Should().BeTrue();
        constant!.Value.Should().Be("#ColorChatLobby");
    }

    [TestMethod]
    public void TryGetStyleConstant_InBaseAndMap_ReturnsMapValue()
    {
        // arrange
        AddStyleConstant(StormModType.Base, """<Constant name="ColorGray" val="a7a7a7" />""");
        AddStyleConstant(StormModType.Map, """<Constant name="ColorGray" val="888888" />""");

        // act
        bool result = _stormCatalog.TryGetStyleConstant("ColorGray", out StormXmlStyleConstantElement? constant);

        // assert
        result.Should().BeTrue();
        constant!.Value.Should().Be("888888");
    }

    [TestMethod]
    public void TryGetStyleConstant_ConstantNotLoaded_ReturnsFalseAndNull()
    {
        // act
        bool result = _stormCatalog.TryGetStyleConstant("ColorGray", out StormXmlStyleConstantElement? constant);

        // assert
        result.Should().BeFalse();
        constant.Should().BeNull();
    }

    [TestMethod]
    public void GetStyleConstant_ConstantLoaded_ReturnsConstant()
    {
        // arrange
        AddStyleConstant(StormModType.Base, """<Constant name="ColorGray" val="a7a7a7" />""");

        // act
        StormXmlStyleConstantElement constant = _stormCatalog.GetStyleConstant("ColorGray");

        // assert
        constant.Value.Should().Be("a7a7a7");
    }

    [TestMethod]
    public void GetStyleConstant_ConstantNotLoaded_ThrowsKeyNotFoundExceptionWithName()
    {
        // act
        Action act = () => _stormCatalog.GetStyleConstant("ColorGray");

        // assert
        act.Should().Throw<KeyNotFoundException>().WithMessage("*ColorGray*");
    }

    [TestMethod]
    public void TryGetStyleConstantValue_ConstantIsNotReference_ReturnsValue()
    {
        // arrange
        AddStyleConstant(StormModType.Base, """<Constant name="ColorGray" val="a7a7a7" />""");

        // act
        bool result = _stormCatalog.TryGetStyleConstantValue("ColorGray", out string? value);

        // assert
        result.Should().BeTrue();
        value.Should().Be("a7a7a7");
    }

    [TestMethod]
    public void TryGetStyleConstantValue_ConstantIsReference_ReturnsReferencedValue()
    {
        // arrange
        AddStyleConstant(StormModType.Base, """<Constant name="ColorChatLobby" val="ffffff" />""");
        AddStyleConstant(StormModType.Base, """<Constant name="ColorInGameAll" val="#ColorChatLobby" />""");

        // act
        bool result = _stormCatalog.TryGetStyleConstantValue("ColorInGameAll", out string? value);

        // assert
        result.Should().BeTrue();
        value.Should().Be("ffffff");
    }

    [TestMethod]
    public void TryGetStyleConstantValue_ChainOfReferences_ReturnsFinalValue()
    {
        // arrange
        AddStyleConstant(StormModType.Base, """<Constant name="ColorA" val="#ColorB" />""");
        AddStyleConstant(StormModType.Base, """<Constant name="ColorB" val="#ColorC" />""");
        AddStyleConstant(StormModType.Base, """<Constant name="ColorC" val="123456" />""");

        // act
        bool result = _stormCatalog.TryGetStyleConstantValue("ColorA", out string? value);

        // assert
        result.Should().BeTrue();
        value.Should().Be("123456");
    }

    [TestMethod]
    public void TryGetStyleConstantValue_ReferencedConstantInOtherLayer_ReturnsReferencedValue()
    {
        // arrange - a map constant that references a base one
        AddStyleConstant(StormModType.Base, """<Constant name="ColorChatLobby" val="ffffff" />""");
        AddStyleConstant(StormModType.Map, """<Constant name="ColorMapChat" val="#ColorChatLobby" />""");

        // act
        bool result = _stormCatalog.TryGetStyleConstantValue("ColorMapChat", out string? value);

        // assert
        result.Should().BeTrue();
        value.Should().Be("ffffff");
    }

    [TestMethod]
    public void TryGetStyleConstantValue_ReferencedConstantNotFound_ReturnsFalse()
    {
        // arrange
        AddStyleConstant(StormModType.Base, """<Constant name="ColorInGameAll" val="#ColorChatLobby" />""");

        // act
        bool result = _stormCatalog.TryGetStyleConstantValue("ColorInGameAll", out string? value);

        // assert
        result.Should().BeFalse();
        value.Should().BeNull();
    }

    [TestMethod]
    [DataRow("ColorA")]
    [DataRow("ColorSelf")]
    public void TryGetStyleConstantValue_ReferencesLoop_ReturnsFalse(string name)
    {
        // arrange - ColorA -> ColorB -> ColorA, and ColorSelf -> ColorSelf
        AddStyleConstant(StormModType.Base, """<Constant name="ColorA" val="#ColorB" />""");
        AddStyleConstant(StormModType.Base, """<Constant name="ColorB" val="#ColorA" />""");
        AddStyleConstant(StormModType.Base, """<Constant name="ColorSelf" val="#ColorSelf" />""");

        // act
        bool result = _stormCatalog.TryGetStyleConstantValue(name, out string? value);

        // assert
        result.Should().BeFalse();
        value.Should().BeNull();
    }

    [TestMethod]
    public void TryGetStyleConstantValue_ConstantNotLoaded_ReturnsFalse()
    {
        // act
        bool result = _stormCatalog.TryGetStyleConstantValue("ColorGray", out string? value);

        // assert
        result.Should().BeFalse();
        value.Should().BeNull();
    }

    [TestMethod]
    public void TryGetStyleConstantValue_StyleTextColorReference_ReturnsConstantValue()
    {
        // arrange - a style's textcolor is a reference, which is looked up without its #
        AddStyleConstant(StormModType.Base, """<Constant name="ColorGray" val="a7a7a7" />""");
        AddStyle(StormModType.Base, """<Style name="TooltipSubscript" textcolor="#ColorGray" />""");

        string textColor = _stormCatalog.GetStyle("TooltipSubscript").Members["textcolor"].Value.RawValue;

        // act
        bool result = _stormCatalog.TryGetStyleConstantValue(textColor.AsSpan(1), out string? value);

        // assert
        result.Should().BeTrue();
        value.Should().Be("a7a7a7");
    }

    [TestMethod]
    public void StyleExists_StyleLoaded_ReturnsTrue()
    {
        // arrange
        AddStyle(StormModType.Base, """<Style name="TimerTitle" height="20" />""");

        // act
        bool result = _stormCatalog.StyleExists("TimerTitle");

        // assert
        result.Should().BeTrue();
    }

    [TestMethod]
    [DataRow("OtherStyle")]
    [DataRow("timertitle")]
    [DataRow("")]
    public void StyleExists_NameNotFound_ReturnsFalse(string name)
    {
        // arrange
        AddStyle(StormModType.Base, """<Style name="TimerTitle" height="20" />""");

        // act
        bool result = _stormCatalog.StyleExists(name);

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public void TryGetStyle_StyleHasNoTextColor_ReturnsTemplateTextColor()
    {
        // arrange - like TimerTitle in the game data, the style has no textcolor of its own
        AddStyle(StormModType.Base, """<Style name="StandardTooltip" textcolor="#ColorWhite" height="16" />""");
        AddStyle(StormModType.Base, """<Style name="TimerTitle" template="StandardTooltip" height="20" />""");

        // act
        bool result = _stormCatalog.TryGetStyle("TimerTitle", out StormXmlStyleElement? style);

        // assert
        result.Should().BeTrue();
        style!.Name.Should().Be("TimerTitle");
        style.Template.Should().Be("StandardTooltip");
        style.Members["textcolor"].Value.RawValue.Should().Be("#ColorWhite");
        style.Members["height"].Value.RawValue.Should().Be("20");
    }

    [TestMethod]
    public void TryGetStyle_TemplateChain_IncludesEveryTemplate()
    {
        // arrange - TooltipSubscript -> StandardTooltip -> StandardBase
        AddStyle(StormModType.Base, """<Style name="StandardBase" textcolor="255,255,255,255" vjustify="Top" />""");
        AddStyle(StormModType.Base, """<Style name="StandardTooltip" template="StandardBase" height="16" />""");
        AddStyle(StormModType.Base, """<Style name="TooltipSubscript" template="StandardTooltip" textcolor="#ColorGray" />""");

        // act
        bool result = _stormCatalog.TryGetStyle("TooltipSubscript", out StormXmlStyleElement? style);

        // assert
        result.Should().BeTrue();
        style!.Members["textcolor"].Value.RawValue.Should().Be("#ColorGray");
        style.Members["height"].Value.RawValue.Should().Be("16");
        style.Members["vjustify"].Value.RawValue.Should().Be("Top");
    }

    [TestMethod]
    public void TryGetStyle_StyleInBaseAndMap_MergesLayersAndTemplate()
    {
        // arrange - the map changes the style's height, the color comes from the template
        AddStyle(StormModType.Base, """<Style name="StandardTooltip" textcolor="#ColorWhite" />""");
        AddStyle(StormModType.Base, """<Style name="TimerTitle" template="StandardTooltip" height="20" />""");
        AddStyle(StormModType.Map, """<Style name="TimerTitle" height="24" />""");

        // act
        bool result = _stormCatalog.TryGetStyle("TimerTitle", out StormXmlStyleElement? style);

        // assert - the map's override leaves out the template, which is kept
        result.Should().BeTrue();
        style!.Template.Should().Be("StandardTooltip");
        style.Members["height"].Value.RawValue.Should().Be("24");
        style.Members["textcolor"].Value.RawValue.Should().Be("#ColorWhite");
    }

    [TestMethod]
    public void TryGetStyle_StyleNotLoaded_ReturnsFalseAndNull()
    {
        // act
        bool result = _stormCatalog.TryGetStyle("TimerTitle", out StormXmlStyleElement? style);

        // assert
        result.Should().BeFalse();
        style.Should().BeNull();
    }

    [TestMethod]
    public void GetStyle_StyleLoaded_ReturnsMergedStyle()
    {
        // arrange
        AddStyle(StormModType.Base, """<Style name="StandardTooltip" textcolor="#ColorWhite" />""");
        AddStyle(StormModType.Base, """<Style name="TimerTitle" template="StandardTooltip" />""");

        // act
        StormXmlStyleElement style = _stormCatalog.GetStyle("TimerTitle");

        // assert
        style.Members["textcolor"].Value.RawValue.Should().Be("#ColorWhite");
    }

    [TestMethod]
    public void GetStyle_StyleNotLoaded_ThrowsKeyNotFoundExceptionWithName()
    {
        // act
        Action act = () => _stormCatalog.GetStyle("TimerTitle");

        // assert
        act.Should().Throw<KeyNotFoundException>().WithMessage("*TimerTitle*");
    }

    [TestMethod]
    public void GetAbilLinkIds_NothingLoaded_ReturnsEmpty()
    {
        // act
        IReadOnlyList<string> ids = _stormCatalog.GetAbilLinkIds();

        // assert
        ids.Should().BeEmpty();
    }

    [TestMethod]
    public void GetAbilLinkIds_AbilLinksInAllLayers_ReturnsIdsInIndexOrder()
    {
        // arrange
        AddAbilLinks();

        // act
        IReadOnlyList<string> ids = _stormCatalog.GetAbilLinkIds(includeCustom: true);

        // assert
        ids.Should().Equal(string.Empty, string.Empty, "attack", "AlarakDiscordStrike", "MapAbility", "CustomAbility");

        // the id of an index is at the same position, the first index is 0
        for (int i = 0; i < ids.Count; i++)
        {
            if (ids[i].Length > 0)
                _stormCatalog.GetAbilLink(ids[i]).Should().Be(i);
        }
    }

    [TestMethod]
    public void GetAbilLinkIds_IncludeCustomNotGiven_ReturnsIdsWithoutCustomIds()
    {
        // arrange
        AddAbilLinks();

        // act
        IReadOnlyList<string> ids = _stormCatalog.GetAbilLinkIds();

        // assert
        ids.Should().Equal(string.Empty, string.Empty, "attack", "AlarakDiscordStrike", "MapAbility");
    }

    [TestMethod]
    public void GetAbilLinkIds_MapUnloadedAfterGet_ReturnedListIsNotChanged()
    {
        // arrange
        AddAbilLinks();

        IReadOnlyList<string> ids = _stormCatalog.GetAbilLinkIds(includeCustom: true);

        // act
        _layeredDataStorage.ClearDataStorage(StormModType.Map);

        // assert
        ids.Should().Contain("MapAbility");
        _stormCatalog.GetAbilLinkIds(includeCustom: true).Should().Equal(string.Empty, string.Empty, "attack", "AlarakDiscordStrike", "CustomAbility");
    }

    [TestMethod]
    [DataRow(2, "attack")]
    [DataRow(3, "AlarakDiscordStrike")]
    [DataRow(4, "MapAbility")]
    [DataRow(5, "CustomAbility")]
    public void TryGetAbilLinkId_IndexHasId_ReturnsTrueAndId(int abilLink, string expectedId)
    {
        // arrange
        AddAbilLinks();

        // act
        bool result = _stormCatalog.TryGetAbilLinkId(abilLink, out string? id);

        // assert
        result.Should().BeTrue();
        id.Should().Be(expectedId);
        _stormCatalog.GetAbilLinkId(abilLink).Should().Be(expectedId);
    }

    [TestMethod]
    [DataRow(-1)]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(6)]
    public void TryGetAbilLinkId_IndexHasNoId_ReturnsFalseAndNull(int abilLink)
    {
        // arrange
        AddAbilLinks();

        // act
        bool result = _stormCatalog.TryGetAbilLinkId(abilLink, out string? id);

        // assert
        result.Should().BeFalse();
        id.Should().BeNull();
    }

    [TestMethod]
    public void GetAbilLinkId_IndexHasNoId_ThrowsKeyNotFoundExceptionWithIndex()
    {
        // arrange
        AddAbilLinks();

        // act
        Action act = () => _stormCatalog.GetAbilLinkId(6);

        // assert
        act.Should().Throw<KeyNotFoundException>().WithMessage("*6*");
    }

    [TestMethod]
    public void TryGetAbilLink_IdHasIndex_ReturnsTrueAndIndex()
    {
        // arrange
        AddAbilLinks();

        // act
        bool result = _stormCatalog.TryGetAbilLink("MapAbility", out int abilLink);

        // assert
        result.Should().BeTrue();
        abilLink.Should().Be(4);
        _stormCatalog.GetAbilLink("MapAbility").Should().Be(4);
    }

    [TestMethod]
    [DataRow("mapability")]
    [DataRow("CAbilEffectTarget")]
    [DataRow("")]
    public void TryGetAbilLink_IdHasNoIndex_ReturnsFalseAndZero(string id)
    {
        // arrange
        AddAbilLinks();

        // act
        bool result = _stormCatalog.TryGetAbilLink(id, out int abilLink);

        // assert
        result.Should().BeFalse();
        abilLink.Should().Be(0);
    }

    [TestMethod]
    public void GetAbilLink_IdHasNoIndex_ThrowsKeyNotFoundExceptionWithId()
    {
        // arrange
        AddAbilLinks();

        // act
        Action act = () => _stormCatalog.GetAbilLink("AlarakSadism");

        // assert
        act.Should().Throw<KeyNotFoundException>().WithMessage("*AlarakSadism*");
    }

    [TestMethod]
    public void GetElementIds_ElementsInAllLayers_ReturnsEachIdOnceSorted()
    {
        // arrange
        AddUnits();

        // act
        IReadOnlyList<string> ids = _stormCatalog.GetElementIds("Unit");

        // assert
        ids.Should().Equal("CustomUnit", "HeroButcher", "HeroMuradin", "MapUnit");
    }

    [TestMethod]
    [DataRow(StormModType.Base, new[] { "HeroButcher", "HeroMuradin" })]
    [DataRow(StormModType.Map, new[] { "HeroMuradin", "MapUnit" })]
    [DataRow(StormModType.Custom, new[] { "CustomUnit" })]
    public void GetElementIds_OneLayer_ReturnsOnlyThatLayersIds(StormModType stormModType, string[] expected)
    {
        // arrange - the map overrides HeroMuradin and adds MapUnit
        AddUnits();

        // act
        IReadOnlyList<string> ids = _stormCatalog.GetElementIds("Unit", stormModType);

        // assert
        ids.Should().Equal(expected);
    }

    [TestMethod]
    public void GetElementIds_EachId_IsFoundByTryGetElement()
    {
        // arrange
        AddUnits();

        // act
        IReadOnlyList<string> ids = _stormCatalog.GetElementIds("unit");

        // assert - the ids are found with the same catalog name, in any casing
        ids.Should().AllSatisfy(id => _stormCatalog.ElementExists("unit", id).Should().BeTrue());
    }

    [TestMethod]
    public void GetElementIds_DefaultElements_AreNotIncluded()
    {
        // arrange - CEffect and CEffectDamage defaults have no id
        AddEffectDefaults();

        // act
        IReadOnlyList<string> ids = _stormCatalog.GetElementIds("Effect");

        // assert
        ids.Should().BeEmpty();
    }

    [TestMethod]
    public void GetElementIds_CatalogHasNoElements_ReturnsEmpty()
    {
        // arrange
        AddUnits();

        // act
        IReadOnlyList<string> ids = _stormCatalog.GetElementIds("Effect");

        // assert
        ids.Should().BeEmpty();
    }

    [TestMethod]
    public void GetElementIds_MapDataClearedAfterward_ListIsUnchanged()
    {
        // arrange
        AddUnits();
        IReadOnlyList<string> ids = _stormCatalog.GetElementIds("Unit");

        // act
        _layeredDataStorage.ClearDataStorage(StormModType.Map);

        // assert
        ids.Should().Contain("MapUnit");
        _stormCatalog.GetElementIds("Unit").Should().NotContain("MapUnit");
    }

    [TestMethod]
    public void GetElementIds_UndefinedStormModType_ThrowsArgumentOutOfRangeException()
    {
        // act
        Action act = () => _stormCatalog.GetElementIds("Unit", (StormModType)99);

        // assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("stormModType");
    }

    [TestMethod]
    public void TryGetElementIdByUnitName_ActorForUnit_ReturnsActorId()
    {
        // arrange
        AddUnitActors();

        // act
        bool result = _stormCatalog.TryGetElementIdByUnitName("Actor", "HeroMuradin", out string? id);

        // assert
        result.Should().BeTrue();
        id.Should().Be("HeroMuradinActor");
    }

    [TestMethod]
    public void TryGetElementIdByUnitName_ReturnedId_IsFoundByTryGetElement()
    {
        // arrange
        AddUnitActors();

        // act
        string id = _stormCatalog.GetElementIdByUnitName("Actor", "HeroMuradin");

        // assert
        _stormCatalog.TryGetElement("Actor", id, out StormXmlElement? actor).Should().BeTrue();
        actor!.Members.GetMember("unitName").Value.RawValue.Should().Be("HeroMuradin");
    }

    [TestMethod]
    public void TryGetElementIdByUnitName_MapActorForSameUnit_ReturnsMapActorId()
    {
        // arrange - a map replaces the unit's actor
        AddUnitActors();
        AddUnitActor(StormModType.Map, """<CActorUnit id="MapMuradinActor" unitName="HeroMuradin" />""");

        // act
        bool result = _stormCatalog.TryGetElementIdByUnitName("Actor", "HeroMuradin", out string? id);

        // assert
        result.Should().BeTrue();
        id.Should().Be("MapMuradinActor");
    }

    [TestMethod]
    public void TryGetElementIdByUnitName_MapDataCleared_ReturnsBaseActorId()
    {
        // arrange
        AddUnitActors();
        AddUnitActor(StormModType.Map, """<CActorUnit id="MapMuradinActor" unitName="HeroMuradin" />""");

        _layeredDataStorage.ClearDataStorage(StormModType.Map);

        // act
        bool result = _stormCatalog.TryGetElementIdByUnitName("Actor", "HeroMuradin", out string? id);

        // assert
        result.Should().BeTrue();
        id.Should().Be("HeroMuradinActor");
    }

    [TestMethod]
    [DataRow("Actor", "HeroButcher")]
    [DataRow("Actor", "heromuradin")]
    [DataRow("Unit", "HeroMuradin")]
    [DataRow("Actor", "")]
    public void TryGetElementIdByUnitName_NotFound_ReturnsFalse(string catalogName, string unitName)
    {
        // arrange - the unit name is case-sensitive, and only the Actor catalog has it
        AddUnitActors();

        // act
        bool result = _stormCatalog.TryGetElementIdByUnitName(catalogName, unitName, out string? id);

        // assert
        result.Should().BeFalse();
        id.Should().BeNull();
    }

    [TestMethod]
    public void TryGetElementIdByUnitName_MapRenamesActorsUnitName_OnlyNewUnitNameFindsActor()
    {
        // arrange - like TownWallRadial6L1, whose unitName is TownWallRadial06L1 in heroesdata.stormmod and TownWallRadial6L1 on some maps
        AddUnitActor(StormModType.Base, """<CActorUnit id="TownWallRadial6L1" unitName="TownWallRadial06L1" />""");
        AddUnitActor(StormModType.Map, """<CActorUnit id="TownWallRadial6L1" unitName="TownWallRadial6L1" />""");

        // act
        bool oldResult = _stormCatalog.TryGetElementIdByUnitName("Actor", "TownWallRadial06L1", out string? oldId);
        bool newResult = _stormCatalog.TryGetElementIdByUnitName("Actor", "TownWallRadial6L1", out string? newId);

        // assert
        oldResult.Should().BeFalse();
        oldId.Should().BeNull();
        newResult.Should().BeTrue();
        newId.Should().Be("TownWallRadial6L1");
    }

    [TestMethod]
    public void TryGetElementIdByUnitName_RenamedInSameLayer_OnlyNewUnitNameFindsActor()
    {
        // arrange - like PlantHorrorOvergrowthPlant, whose map file defines it with unitName OvergrowthPlant and then PlantHorrorOvergrowthPlant
        AddUnitActor(StormModType.Map, """<CActorUnit id="PlantHorrorOvergrowthPlant" unitName="OvergrowthPlant" />""");
        AddUnitActor(StormModType.Map, """<CActorUnit id="PlantHorrorOvergrowthPlant" unitName="PlantHorrorOvergrowthPlant" />""");

        // act
        bool oldResult = _stormCatalog.TryGetElementIdByUnitName("Actor", "OvergrowthPlant", out _);
        bool newResult = _stormCatalog.TryGetElementIdByUnitName("Actor", "PlantHorrorOvergrowthPlant", out string? newId);

        // assert
        oldResult.Should().BeFalse();
        newResult.Should().BeTrue();
        newId.Should().Be("PlantHorrorOvergrowthPlant");
    }

    [TestMethod]
    public void TryGetElementIdByUnitName_HigherLayerActorRenamed_ReturnsLowerLayerActorForUnit()
    {
        // arrange - the map's actor was for the unit before it was renamed, the base actor still is
        AddUnitActor(StormModType.Base, """<CActorUnit id="BaseWallActor" unitName="TownWall" />""");
        AddUnitActor(StormModType.Map, """<CActorUnit id="MapWallActor" unitName="TownWall" />""");
        AddUnitActor(StormModType.Map, """<CActorUnit id="MapWallActor" unitName="MapTownWall" />""");

        // act
        bool result = _stormCatalog.TryGetElementIdByUnitName("Actor", "TownWall", out string? id);

        // assert
        result.Should().BeTrue();
        id.Should().Be("BaseWallActor");
    }

    [TestMethod]
    public void TryGetElementIdByUnitName_TwoActorsForSameUnit_ReturnsOneLoadedLast()
    {
        // arrange - like DeadHeroResurrectSpirit in the game data, which two actors have
        AddUnitActor(StormModType.Base, """<CActorUnit id="PVEResurrectSpirit" unitName="DeadHeroResurrectSpirit" />""");
        AddUnitActor(StormModType.Base, """<CActorUnit id="DeadHeroResurrectSpirit" unitName="DeadHeroResurrectSpirit" />""");

        // act
        bool result = _stormCatalog.TryGetElementIdByUnitName("Actor", "DeadHeroResurrectSpirit", out string? id);

        // assert
        result.Should().BeTrue();
        id.Should().Be("DeadHeroResurrectSpirit");
    }

    [TestMethod]
    public void TryGetElementIdByUnitName_LaterActorRenamedByHigherLayer_ReturnsEarlierActorOfSameLayer()
    {
        // arrange - both base actors are for the unit, then the map renames the one loaded last, so the other one is still for the unit
        AddUnitActor(StormModType.Base, """<CActorUnit id="PVEResurrectSpirit" unitName="DeadHeroResurrectSpirit" />""");
        AddUnitActor(StormModType.Base, """<CActorUnit id="DeadHeroResurrectSpirit" unitName="DeadHeroResurrectSpirit" />""");
        AddUnitActor(StormModType.Map, """<CActorUnit id="DeadHeroResurrectSpirit" unitName="MapResurrectSpirit" />""");

        // act
        bool result = _stormCatalog.TryGetElementIdByUnitName("Actor", "DeadHeroResurrectSpirit", out string? id);

        // assert
        result.Should().BeTrue();
        id.Should().Be("PVEResurrectSpirit");
    }

    [TestMethod]
    public void TryGetElementIdByUnitName_LaterActorRenamedInSameLayer_ReturnsEarlierActor()
    {
        // arrange - the actor loaded last is renamed later in the same layer, so the earlier one is still for the unit
        AddUnitActor(StormModType.Map, """<CActorUnit id="FirstWallActor" unitName="TownWall" />""");
        AddUnitActor(StormModType.Map, """<CActorUnit id="SecondWallActor" unitName="TownWall" />""");
        AddUnitActor(StormModType.Map, """<CActorUnit id="SecondWallActor" unitName="MapTownWall" />""");

        // act
        bool result = _stormCatalog.TryGetElementIdByUnitName("Actor", "TownWall", out string? id);

        // assert
        result.Should().BeTrue();
        id.Should().Be("FirstWallActor");
    }

    [TestMethod]
    public void TryGetElementIdByUnitName_EarlierActorDefinedAgainWithSameUnitName_ReturnsIt()
    {
        // arrange - a later definition of the first actor with the same unit name makes it the one loaded last
        AddUnitActor(StormModType.Base, """<CActorUnit id="FirstWallActor" unitName="TownWall" />""");
        AddUnitActor(StormModType.Base, """<CActorUnit id="SecondWallActor" unitName="TownWall" />""");
        AddUnitActor(StormModType.Base, """<CActorUnit id="FirstWallActor" unitName="TownWall" />""");

        // act
        bool result = _stormCatalog.TryGetElementIdByUnitName("Actor", "TownWall", out string? id);

        // assert
        result.Should().BeTrue();
        id.Should().Be("FirstWallActor");
    }

    [TestMethod]
    public void TryGetElementIdByUnitName_LaterDefinitionWithoutUnitName_StillFindsActor()
    {
        // arrange - an override that leaves out the unitName keeps it
        AddUnitActor(StormModType.Base, """<CActorUnit id="HeroMuradinActor" unitName="HeroMuradin" />""");
        _layeredDataStorage.GetDataStorage(StormModType.Map).AddElementWithId(
            XmlReaderHelper.GetStormXmlElement("""<CActorUnit id="HeroMuradinActor"><Scale value="1.1" /></CActorUnit>"""),
            "Actor");

        // act
        bool result = _stormCatalog.TryGetElementIdByUnitName("Actor", "HeroMuradin", out string? id);

        // assert
        result.Should().BeTrue();
        id.Should().Be("HeroMuradinActor");
    }

    [TestMethod]
    public void GetElementIdByUnitName_ActorRenamed_ThrowsKeyNotFoundExceptionForOldUnitName()
    {
        // arrange
        AddUnitActor(StormModType.Base, """<CActorUnit id="TownWallRadial21L1" unitName="TownWallRadial2lL1" />""");
        AddUnitActor(StormModType.Map, """<CActorUnit id="TownWallRadial21L1" unitName="TownWallRadial21L1" />""");

        // act
        Action act = () => _stormCatalog.GetElementIdByUnitName("Actor", "TownWallRadial2lL1");

        // assert
        act.Should().Throw<KeyNotFoundException>().WithMessage("*Actor,TownWallRadial2lL1*");
    }

    [TestMethod]
    public void TryGetElementIdByUnitName_CatalogNameWithDifferentCasing_ReturnsActorId()
    {
        // arrange
        AddUnitActors();

        // act
        bool result = _stormCatalog.TryGetElementIdByUnitName("ACTOR", "HeroMuradin", out string? id);

        // assert
        result.Should().BeTrue();
        id.Should().Be("HeroMuradinActor");
    }

    [TestMethod]
    public void GetElementIdByUnitName_ActorForUnit_ReturnsActorId()
    {
        // arrange
        AddUnitActors();

        // act
        string id = _stormCatalog.GetElementIdByUnitName("Actor", "MuradinStormBoltMissileUnit");

        // assert
        id.Should().Be("MuradinStormBoltMissile");
    }

    [TestMethod]
    public void GetElementIdByUnitName_NotFound_ThrowsKeyNotFoundExceptionWithCatalogNameAndUnitName()
    {
        // act
        Action act = () => _stormCatalog.GetElementIdByUnitName("Actor", "HeroMuradin");

        // assert
        act.Should().Throw<KeyNotFoundException>().WithMessage("*Actor,HeroMuradin*");
    }

    [TestMethod]
    public void GetGameStrings_GameStringsInAllLayers_ReturnsEachWithHighestLayerValue()
    {
        // arrange
        AddGameString(StormModType.Base, "Unit/Name/HeroMuradin", "Muradin");
        AddGameString(StormModType.Base, "Unit/Name/HeroButcher", "The Butcher");
        AddGameString(StormModType.Map, "Unit/Name/HeroMuradin", "Map Muradin");

        // act
        IReadOnlyDictionary<string, string> gameStrings = _stormCatalog.GetGameStrings();

        // assert
        gameStrings.Should().HaveCount(2);
        gameStrings["Unit/Name/HeroMuradin"].Should().Be("Map Muradin");
        gameStrings["Unit/Name/HeroButcher"].Should().Be("The Butcher");
    }

    [TestMethod]
    public void GetGameStrings_SameValuesAsTryGetGameString()
    {
        // arrange
        AddGameString(StormModType.Base, "Unit/Name/HeroMuradin", "Muradin");
        AddGameString(StormModType.Custom, "Unit/Name/HeroMuradin", "Custom Muradin");
        AddGameString(StormModType.Map, "Unit/Name/HeroButcher", "The Butcher");

        // act
        IReadOnlyDictionary<string, string> gameStrings = _stormCatalog.GetGameStrings();

        // assert
        foreach ((string id, string value) in gameStrings)
            _stormCatalog.GetGameString(id).Should().Be(value);
    }

    [TestMethod]
    public void GetGameStrings_NoGameStringsLoaded_ReturnsEmpty()
    {
        // act
        IReadOnlyDictionary<string, string> gameStrings = _stormCatalog.GetGameStrings();

        // assert
        gameStrings.Should().BeEmpty();
    }

    [TestMethod]
    public void GetGameStrings_GameStringsClearedAfterward_DictionaryIsUnchanged()
    {
        // arrange
        AddGameString(StormModType.Base, "Unit/Name/HeroMuradin", "Muradin");
        IReadOnlyDictionary<string, string> gameStrings = _stormCatalog.GetGameStrings();

        // act
        _layeredDataStorage.ClearGameStrings();

        // assert
        gameStrings.Should().ContainKey("Unit/Name/HeroMuradin");
        _stormCatalog.GetGameStrings().Should().BeEmpty();
    }

    // adds the style constant to the data storage of the given layer, the same way loading a .stormstyle file does
    private void AddStyleConstant(StormModType stormModType, string xml)
    {
        _layeredDataStorage.GetDataStorage(stormModType).AddStyleConstantElement(XmlReaderHelper.GetStormXmlStyleConstantElement(xml));
    }

    // adds the style to the data storage of the given layer, the same way loading a .stormstyle file does
    private void AddStyle(StormModType stormModType, string xml)
    {
        _layeredDataStorage.GetDataStorage(stormModType).AddStyleElement(XmlReaderHelper.GetStormXmlStyleElement(xml));
    }

    // Unit,HeroMuradin (LifeMax 2765, LifeRegenRate 5.7617, EnergyMax 500) with its LevelScalingArray on CHero Muradin, in the base layer
    private void AddMuradin(string lifeScaling = "0.040000")
    {
        DataStorage dataStorage = _layeredDataStorage.GetDataStorage(StormModType.Base);

        dataStorage.AddBaseClassCatalogName(XmlReaderHelper.GetStormXmlElement("<CUnit />"), "Unit");
        dataStorage.AddElementWithId(
            XmlReaderHelper.GetStormXmlElement(
                """
                <CUnit id="HeroMuradin">
                  <LifeStart value="2765" />
                  <LifeMax value="2765" />
                  <LifeRegenRate value="5.7617" />
                  <EnergyMax value="500" />
                </CUnit>
                """),
            "Unit");

        AddMuradinScaling(StormModType.Base, lifeScaling);
    }

    // two default elements (indexes 1 and 2), then the ids from index 3
    private void AddAbilLinks()
    {
        AbilLinkCache baseAbilLinkCache = _layeredDataStorage.GetDataStorage(StormModType.Base).AbilLinkCache;
        baseAbilLinkCache.AddDefaultElement("CAbil");
        baseAbilLinkCache.AddDefaultElement("CAbilEffectTarget");
        baseAbilLinkCache.AddId("attack");
        baseAbilLinkCache.AddId("AlarakDiscordStrike");

        AbilLinkCache mapAbilLinkCache = _layeredDataStorage.GetDataStorage(StormModType.Map).AbilLinkCache;
        mapAbilLinkCache.AddId("attack");
        mapAbilLinkCache.AddId("MapAbility");

        _layeredDataStorage.GetDataStorage(StormModType.Custom).AbilLinkCache.AddId("CustomAbility");

        // as the loader does after loading, so the indexes are worked out
        _layeredDataStorage.RefreshCaches();
    }

    // the LevelScalingArray of CHero Muradin, the same shape as in the game data
    private void AddMuradinScaling(StormModType stormModType, string lifeScaling)
    {
        _layeredDataStorage.GetDataStorage(stormModType).AddLevelScalingElementValue(XmlReaderHelper.GetStormXmlElement(
            $"""
            <CHero id="Muradin">
              <LevelScalingArray Ability="MuradinStormBolt">
                <Modifications>
                  <Catalog value="Unit" />
                  <Entry value="HeroMuradin" />
                  <Field value="LifeMax" />
                  <Value value="{lifeScaling}" />
                  <AffectedByOverdrive value="1" />
                </Modifications>
                <Modifications>
                  <Catalog value="Unit" />
                  <Entry value="HeroMuradin" />
                  <Field value="LifeRegenRate" />
                  <Value value="0.040000" />
                  <AffectedByOverdrive value="1" />
                </Modifications>
              </LevelScalingArray>
            </CHero>
            """).Members.GetMember("LevelScalingArray"));
    }

    // Effect,ChildDamage (Amount 120) with parent Effect,ParentDamage (Kind Spell), in the base layer
    private void AddMergeableElements()
    {
        DataStorage dataStorage = _layeredDataStorage.GetDataStorage(StormModType.Base);

        dataStorage.AddBaseClassCatalogName(XmlReaderHelper.GetStormXmlElement("<CEffectDamage />"), "Effect");
        dataStorage.AddElementWithId(
            XmlReaderHelper.GetStormXmlElement(
                """
                <CEffectDamage default="1" id="ParentDamage">
                  <Kind value="Spell" />
                </CEffectDamage>
                """),
            "Effect");
        dataStorage.AddElementWithId(
            XmlReaderHelper.GetStormXmlElement(
                """
                <CEffectDamage id="ChildDamage" parent="ParentDamage">
                  <Amount value="120" />
                </CEffectDamage>
                """),
            "Effect");
    }

    // the actors of the HeroMuradin unit and of its storm bolt missile, in the base layer
    private void AddUnitActors()
    {
        AddUnitActor(StormModType.Base, """<CActorUnit id="HeroMuradinActor" unitName="HeroMuradin" />""");
        AddUnitActor(StormModType.Base, """<CActorMissile id="MuradinStormBoltMissile" unitName="MuradinStormBoltMissileUnit" />""");
    }

    // adds an actor and the id by its unitName to the data storage of the given layer, the same way loading an XML file does (see StormModContainer)
    private void AddUnitActor(StormModType stormModType, string xml)
    {
        StormXmlElement actor = XmlReaderHelper.GetStormXmlElement(xml);
        DataStorage dataStorage = _layeredDataStorage.GetDataStorage(stormModType);

        dataStorage.AddBaseClassCatalogName(actor, "Actor");
        dataStorage.AddIdByUnitName("Actor", actor.Members.GetMember("unitName").Value.RawValue, actor.Id!);
        dataStorage.AddElementWithId(actor, "Actor");
    }

    // HeroMuradin and HeroButcher in the base layer, HeroMuradin (overridden) and MapUnit in the map layer, and CustomUnit in the custom layer
    private void AddUnits()
    {
        _layeredDataStorage.GetDataStorage(StormModType.Base).AddBaseClassCatalogName(XmlReaderHelper.GetStormXmlElement("<CUnit />"), "Unit");

        AddUnit(StormModType.Base, "HeroMuradin");
        AddUnit(StormModType.Base, "HeroButcher");
        AddUnit(StormModType.Map, "HeroMuradin");
        AddUnit(StormModType.Map, "MapUnit");
        AddUnit(StormModType.Custom, "CustomUnit");

        void AddUnit(StormModType stormModType, string id) =>
            _layeredDataStorage.GetDataStorage(stormModType).AddElementWithId(XmlReaderHelper.GetStormXmlElement($"""<CUnit id="{id}" />"""), "Unit");
    }

    // CEffect (Chance 0.5, Marker Damage) as the Effect catalog's base class default, and CEffectDamage (Chance 1, Kind Basic), in the base layer
    private void AddEffectDefaults()
    {
        DataStorage dataStorage = _layeredDataStorage.GetDataStorage(StormModType.Base);

        StormXmlElement effectDefault = XmlReaderHelper.GetStormXmlElement("""<CEffect default="1"><Chance value="0.5" /><Marker value="Damage" /></CEffect>""");
        StormXmlElement effectDamageDefault = XmlReaderHelper.GetStormXmlElement("""<CEffectDamage default="1"><Chance value="1" /><Kind value="Basic" /></CEffectDamage>""");

        dataStorage.AddBaseClassCatalogName(effectDefault, "Effect");
        dataStorage.AddBaseClassCatalogName(effectDamageDefault, "Effect");
        dataStorage.AddElementWithNoId(effectDefault);
        dataStorage.AddElementWithNoId(effectDamageDefault);
    }

    // adds an element with no id to the data storage of the given layer
    private void AddDefaultElement(StormModType stormModType, string xml)
    {
        _layeredDataStorage.GetDataStorage(stormModType).AddElementWithNoId(XmlReaderHelper.GetStormXmlElement(xml));
    }

    // adds the class element's catalog name the same way loading an XML file does
    private void AddBaseClassCatalogName(StormModType stormModType, string elementNameWithDeclaration, string catalogName)
    {
        _layeredDataStorage.GetDataStorage(stormModType).AddBaseClassCatalogName(XmlReaderHelper.GetStormXmlElement($"<{elementNameWithDeclaration} />"), catalogName);
    }

    // adds the const element directly to the data storage of the given layer
    private void AddConst(string id, string value, StormModType stormModType = StormModType.Base)
    {
        _layeredDataStorage.GetDataStorage(stormModType).AddConstElement(XmlReaderHelper.GetStormXmlConstElement($"""<const id="{id}" value="{value}" />"""));
    }

    // adds the gamestring directly to the text cache of the given layer
    private void AddGameString(StormModType stormModType, string id, string value)
    {
        _layeredDataStorage.GetDataStorage(stormModType).TextCache.GameStringsById.Dictionary.Add(id, new StringValue(value, StormFileHelper.CreateStormFile()));
    }

    // adds the asset string directly to the text cache of the given layer
    private void AddAssetString(StormModType stormModType, string id, string value)
    {
        _layeredDataStorage.GetDataStorage(stormModType).TextCache.AssetTextsById.Dictionary.Add(id, new StringValue(value, StormFileHelper.CreateStormFile()));
    }

    // adds the layout file directly to the file cache of the given layer, keyed by the normalized path like the loaded files are
    private StormFile AddStormLayoutFile(StormModType stormModType, string relativePath)
    {
        StormFile stormFile = StormFileHelper.CreateStormFile();
        _layeredDataStorage.GetDataStorage(stormModType).FileCache.StormLayoutFilesByRelativePath.Dictionary[PathNormalizer.NormalizePath(relativePath)] = stormFile;

        return stormFile;
    }

    // adds the asset file directly to the file cache of the given layer, keyed by the normalized path like the loaded files are
    private StormFile AddAssetFile(StormModType stormModType, string relativePath)
    {
        StormFile stormFile = StormFileHelper.CreateStormFile();
        _layeredDataStorage.GetDataStorage(stormModType).FileCache.AssetFilesByRelativePath.Dictionary[PathNormalizer.NormalizePath(relativePath)] = stormFile;

        return stormFile;
    }
}
