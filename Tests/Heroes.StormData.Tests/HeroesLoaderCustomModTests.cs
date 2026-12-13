using System.Xml.Linq;

namespace Heroes.StormData.Tests;

/// <summary>
/// Tests <see cref="HeroesLoader.LoadWithEmpty"/>, <see cref="HeroesLoader.LoadCustomMod(ManualModLoader, CancellationToken)"/>, and <see cref="HeroesLoader.UnloadCustomMods"/>,
/// with the data loaded the same way as from files.
/// </summary>
[TestClass]
public sealed class HeroesLoaderCustomModTests
{
    private const string ModName = "test";

    private readonly HeroesLoader _heroesLoader = HeroesLoader.LoadWithEmpty();

    [TestMethod]
    public void LoadWithEmpty_NothingLoaded_IsEmptyWithCurrentDirectoryAsRoot()
    {
        // act
        HeroesLoader heroesLoader = HeroesLoader.LoadWithEmpty();

        // assert
        heroesLoader.RootDirectory.Should().Be(Directory.GetCurrentDirectory());
        heroesLoader.HeroesVersion.Should().BeNull();
        heroesLoader.ModsInfoFile.Should().BeNull();
        heroesLoader.GetMapTitles().Should().BeEmpty();
        heroesLoader.GetLoadedStormModContainers().Should().BeEmpty();
    }

    [TestMethod]
    public void LoadWithEmpty_LoadStormModsAndGameStrings_LoadsNothing()
    {
        // act
        _heroesLoader.LoadGameStrings(StormLocale.ENUS);

        // assert
        _heroesLoader.IsStormModsLoaded.Should().BeTrue();
        _heroesLoader.GameStringsLocale.Should().Be(StormLocale.ENUS);
        _heroesLoader.StormCatalog.GetGameStrings().Should().BeEmpty();
    }

    [TestMethod]
    public void LoadCustomMod_Elements_ElementsAreInTheCustomLayerWithTheirCatalog()
    {
        // arrange
        ManualModLoader manualModLoader = new ManualModLoader(ModName)
            .AddElements([XElement.Parse("""<CUnit id="HeroAbathur"><LifeMax value="685" /></CUnit>""")])
            .AddElements("""<CEffectDamage id="AbathurDamage"><Amount value="10" /></CEffectDamage>""");

        // act
        _heroesLoader.LoadCustomMod(manualModLoader);

        // assert
        _heroesLoader.StormCatalog.GetElement("Unit", "HeroAbathur").Members.GetMember("LifeMax").Value.RawValue.Should().Be("685");
        _heroesLoader.StormCatalog.GetElement("Effect", "AbathurDamage").Members.GetMember("Amount").Value.RawValue.Should().Be("10");
        _heroesLoader.StormCatalog.GetElementIds("Unit", StormModType.Custom).Should().Equal("HeroAbathur");
    }

    [TestMethod]
    public void LoadCustomMod_ConstBeforeElement_ConstIsResolvedInTheElement()
    {
        // arrange
        ManualModLoader manualModLoader = new ManualModLoader(ModName)
            .AddElements(
                """
                <Catalog>
                  <const id="$AbathurLife" value="685" />
                  <CUnit id="HeroAbathur">
                    <LifeMax value="$AbathurLife" />
                  </CUnit>
                </Catalog>
                """);

        // act
        _heroesLoader.LoadCustomMod(manualModLoader);

        // assert
        _heroesLoader.StormCatalog.GetElement("Unit", "HeroAbathur").Members.GetMember("LifeMax").Value.RawValue.Should().Be("685");
    }

    [TestMethod]
    public void LoadCustomMod_ElementWithLevelScalingArray_ScalingIsLoaded()
    {
        // arrange
        ManualModLoader manualModLoader = new ManualModLoader(ModName)
            .AddElements(
                """
                <CUnit id="HeroMuradin">
                  <LifeMax value="2765" />
                </CUnit>
                <CHero id="Muradin">
                  <LevelScalingArray Ability="MuradinStormBolt">
                    <Modifications>
                      <Catalog value="Unit" />
                      <Entry value="HeroMuradin" />
                      <Field value="LifeMax" />
                      <Value value="0.040000" />
                    </Modifications>
                  </LevelScalingArray>
                </CHero>
                """);

        // act
        _heroesLoader.LoadCustomMod(manualModLoader);

        // assert
        _heroesLoader.StormCatalog.TryGetScaling("Unit", "HeroMuradin", "LifeMax", out StormNumber scaling).Should().BeTrue();
        scaling.Value.Should().Be(0.04);
    }

    [TestMethod]
    public void LoadCustomMod_TwoMods_LaterModOverridesTheEarlierOne()
    {
        // arrange
        ManualModLoader first = new ManualModLoader("first").AddElements("""<CUnit id="HeroAbathur"><LifeMax value="685" /><Speed value="4" /></CUnit>""");
        ManualModLoader second = new ManualModLoader("second").AddElements("""<CUnit id="HeroAbathur"><LifeMax value="700" /></CUnit>""");

        // act
        _heroesLoader.LoadCustomMod(first);
        _heroesLoader.LoadCustomMod(second);

        // assert
        StormXmlElement element = _heroesLoader.StormCatalog.GetElement("Unit", "HeroAbathur");
        element.Members.GetMember("LifeMax").Value.RawValue.Should().Be("700");
        element.Members.GetMember("Speed").Value.RawValue.Should().Be("4");
    }

    [TestMethod]
    public void LoadCustomMod_ElementReadBeforeLaterMod_ReturnsElementWithLaterModValues()
    {
        // arrange - the element is merged and cached before the second mod is loaded.
        // it has a parent, so the cached element is a merged copy, not the stored element that the second mod is merged into
        _heroesLoader.LoadCustomMod(new ManualModLoader("first")
            .AddElements("""<CUnit default="1" id="AbathurParent"><Speed value="4" /></CUnit>""")
            .AddElements("""<CUnit id="HeroAbathur" parent="AbathurParent"><LifeMax value="685" /></CUnit>"""));
        StormXmlElement before = _heroesLoader.StormCatalog.GetElement("Unit", "HeroAbathur");

        // act
        _heroesLoader.LoadCustomMod(new ManualModLoader("second").AddElements("""<CUnit id="HeroAbathur"><LifeMax value="700" /></CUnit>"""));

        // assert
        StormXmlElement after = _heroesLoader.StormCatalog.GetElement("Unit", "HeroAbathur");
        before.Members.GetMember("LifeMax").Value.RawValue.Should().Be("685");
        after.Should().NotBeSameAs(before);
        after.Members.GetMember("LifeMax").Value.RawValue.Should().Be("700");
        after.Members.GetMember("Speed").Value.RawValue.Should().Be("4");
    }

    [TestMethod]
    public void LoadCustomMod_GameStringParsedBeforeElementLoaded_ParsesWithTheElementAfterwards()
    {
        // arrange - the reference to the missing element is cached as not found before the mod is loaded.
        // the base stormmods are loaded first, as LoadCustomMod would load them (which also refreshes the caches)
        const string gameString = """<d ref="Effect,AbathurDamage,Amount"/>""";
        _heroesLoader.LoadStormMods();
        string before = _heroesLoader.StormCatalog.ParseGameString(gameString).RawText;

        // act
        _heroesLoader.LoadCustomMod(new ManualModLoader(ModName).AddElements("""<CEffectDamage id="AbathurDamage"><Amount value="10" /></CEffectDamage>"""));

        // assert
        before.Should().Be("0");
        _heroesLoader.StormCatalog.ParseGameString(gameString).RawText.Should().Be("10");
    }

    [TestMethod]
    public void LoadCustomMod_AbilityElements_AbilLinksHaveIndexesAfterEachLoad()
    {
        // arrange
        _heroesLoader.LoadCustomMod(new ManualModLoader("first").AddElements("""<CAbilEffectTarget id="AbathurFirstAbil" />"""));
        _heroesLoader.StormCatalog.TryGetAbilLink("AbathurFirstAbil", out int firstAbilLink).Should().BeTrue();

        // act
        _heroesLoader.LoadCustomMod(new ManualModLoader("second").AddElements("""<CAbilEffectTarget id="AbathurSecondAbil" />"""));

        // assert
        _heroesLoader.StormCatalog.GetAbilLink("AbathurFirstAbil").Should().Be(firstAbilLink);
        _heroesLoader.StormCatalog.GetAbilLink("AbathurSecondAbil").Should().BeGreaterThan(firstAbilLink);
        _heroesLoader.StormCatalog.GetAbilLinkIds(includeCustom: true).Should().Contain(["AbathurFirstAbil", "AbathurSecondAbil"]);
    }

    [TestMethod]
    public void StormCatalog_ReadFromManyThreadsAfterLoad_ReturnsTheSameAsOneThread()
    {
        // arrange - elements with a parent, so each one is merged and cached the first time it is read
        const int elementCount = 200;

        ManualModLoader manualModLoader = new ManualModLoader(ModName)
            .AddElements("""<CEffectDamage default="1" id="AbathurParentDamage"><Kind value="Spell" /></CEffectDamage>""")
            .AddElements("""<CAbilEffectTarget id="AbathurAbil" />""");

        for (int i = 0; i < elementCount; i++)
            manualModLoader.AddElements($"""<CEffectDamage id="AbathurDamage{i}" parent="AbathurParentDamage"><Amount value="{i}" /></CEffectDamage>""");

        _heroesLoader.LoadCustomMod(manualModLoader);
        StormCatalog stormCatalog = _heroesLoader.StormCatalog;

        // act - the threads merge the same elements at the same time, through the element and gamestring methods
        string[] parsedGameStrings = new string[elementCount * 10];
        StormXmlElement[] elements = new StormXmlElement[elementCount * 10];
        int[] abilLinks = new int[elementCount * 10];

        Parallel.For(0, elementCount * 10, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(4, Environment.ProcessorCount) }, i =>
        {
            int element = i % elementCount;

            parsedGameStrings[i] = stormCatalog.ParseGameString($"""<d ref="Effect,AbathurDamage{element},Amount*2"/>""").RawText;
            elements[i] = stormCatalog.GetElement("Effect", $"AbathurDamage{element}");
            abilLinks[i] = stormCatalog.GetAbilLink("AbathurAbil");
        });

        // assert
        for (int i = 0; i < elementCount * 10; i++)
        {
            int element = i % elementCount;

            parsedGameStrings[i].Should().Be((element * 2).ToString(CultureInfo.InvariantCulture));
            elements[i].Should().BeSameAs(stormCatalog.GetElement("Effect", $"AbathurDamage{element}"));
            elements[i].Members.GetMember("Kind").Value.RawValue.Should().Be("Spell");
            abilLinks[i].Should().Be(abilLinks[0]);
        }
    }

    [TestMethod]
    public void LoadCustomMod_Loaded_HasCustomContainerWithAFilePerAddCall()
    {
        // arrange
        ManualModLoader manualModLoader = new ManualModLoader(ModName)
            .AddElements("""<CUnit id="A" />""")
            .AddElements("""<CUnit id="B" />""")
            .AddStormStyleElements("""<Constant name="ColorRed" val="ff0000" />""")
            .AddAssetTexts(["UI/Image=assets\\textures\\image.dds"]);

        // act
        _heroesLoader.LoadCustomMod(manualModLoader);

        // assert
        StormModContainer stormModContainer = _heroesLoader.GetLoadedStormModContainers().Should().ContainSingle().Subject;
        stormModContainer.StormModType.Should().Be(StormModType.Custom);
        stormModContainer.LoadedXmlFiles.Select(x => x.RelativePath).Should().Equal(Path.Join("custom", ModName, "elements1.xml"), Path.Join("custom", ModName, "elements2.xml"));
        stormModContainer.LoadedXmlFiles.Should().AllSatisfy(x => x.StormModName.Should().Be(ModName));
        stormModContainer.LoadedFontStylesFiles.Should().ContainSingle();
        stormModContainer.LoadedAssetsTextFiles.Should().ContainSingle();
        stormModContainer.LoadedGameStringFiles.Should().BeEmpty();
    }

    [TestMethod]
    public void LoadCustomMod_ElementsAddedAfterLoad_AreNotLoaded()
    {
        // arrange
        XElement element = XElement.Parse("""<CUnit id="A"><LifeMax value="1" /></CUnit>""");
        ManualModLoader manualModLoader = new ManualModLoader(ModName).AddElements([element]);

        // act
        _heroesLoader.LoadCustomMod(manualModLoader);
        manualModLoader.AddElements("""<CUnit id="B" />""");
        element.Element("LifeMax")!.SetAttributeValue("value", "2");

        // assert
        _heroesLoader.StormCatalog.ElementExists("Unit", "B").Should().BeFalse();
        _heroesLoader.StormCatalog.GetElement("Unit", "A").Members.GetMember("LifeMax").Value.RawValue.Should().Be("1");
    }

    [TestMethod]
    public void LoadCustomMod_GameStringsLoadedAfter_GameStringsAreLoaded()
    {
        // arrange
        ManualModLoader manualModLoader = new ManualModLoader(ModName)
            .AddGameStrings(["Unit/Name/HeroAbathur=Abathur", "Empty"], StormLocale.ENUS)
            .AddGameStrings(["Unit/Name/HeroAbathur=Abathur (de)"], StormLocale.DEDE);

        // act
        _heroesLoader.LoadCustomMod(manualModLoader);
        _heroesLoader.LoadGameStrings(StormLocale.ENUS);

        // assert
        _heroesLoader.StormCatalog.GetGameString("Unit/Name/HeroAbathur").Should().Be("Abathur");
        _heroesLoader.StormCatalog.GetGameString("Empty").Should().BeEmpty();
    }

    [TestMethod]
    public void LoadCustomMod_GameStringsLoadedBefore_ModGameStringsOfThatLocaleAreAdded()
    {
        // arrange
        ManualModLoader manualModLoader = new ManualModLoader(ModName)
            .AddGameStrings(["Unit/Name/HeroAbathur=Abathur"], StormLocale.ENUS);

        _heroesLoader.LoadGameStrings(StormLocale.ENUS);

        // act
        _heroesLoader.LoadCustomMod(manualModLoader);

        // assert
        _heroesLoader.StormCatalog.GetGameString("Unit/Name/HeroAbathur").Should().Be("Abathur");
        _heroesLoader.GetLoadedStormModContainers().Should().ContainSingle().Which.LoadedGameStringFiles.Should().ContainSingle()
            .Which.RelativePath.Should().Be(Path.Join("custom", ModName, "enus.stormdata", "localizeddata", "gamestrings.txt"));
    }

    [TestMethod]
    public void LoadCustomMod_GameStringsReloadedWithAnotherLocale_HasTheGameStringsOfThatLocale()
    {
        // arrange
        ManualModLoader manualModLoader = new ManualModLoader(ModName)
            .AddGameStrings(["Unit/Name/HeroAbathur=Abathur", "OnlyEnus=1"], StormLocale.ENUS)
            .AddGameStrings(["Unit/Name/HeroAbathur=Abathur (de)"], StormLocale.DEDE);

        _heroesLoader.LoadCustomMod(manualModLoader);
        _heroesLoader.LoadGameStrings(StormLocale.ENUS);

        // act
        _heroesLoader.LoadGameStrings(StormLocale.DEDE);

        // assert
        _heroesLoader.StormCatalog.GetGameString("Unit/Name/HeroAbathur").Should().Be("Abathur (de)");
        _heroesLoader.StormCatalog.GameStringExists("OnlyEnus").Should().BeFalse();
    }

    [TestMethod]
    public void LoadCustomMod_AssetTexts_AreLoaded()
    {
        // arrange
        ManualModLoader manualModLoader = new ManualModLoader(ModName)
            .AddAssetTexts(["UI/Image=Assets\\Textures\\image.dds", "UI/Image=Assets\\Textures\\other.dds"]);

        // act
        _heroesLoader.LoadCustomMod(manualModLoader);

        // assert - a later line replaces the earlier one, as in an assets.txt file
        _heroesLoader.StormCatalog.GetAssetString("UI/Image").Should().Be("Assets\\Textures\\other.dds");
    }

    [TestMethod]
    public void LoadCustomMod_StormStyleElements_AreLoaded()
    {
        // arrange
        ManualModLoader manualModLoader = new ManualModLoader(ModName)
            .AddStormStyleElements(
            [
                XElement.Parse("""<Constant name="ColorRed" val="ff0000" />"""),
                XElement.Parse("""<Style name="RedText" textcolor="#ColorRed" />"""),
            ]);

        // act
        _heroesLoader.LoadCustomMod(manualModLoader);

        // assert
        _heroesLoader.StormCatalog.TryGetStyleConstantValue("ColorRed", out string? value).Should().BeTrue();
        value.Should().Be("ff0000");
        _heroesLoader.StormCatalog.StyleExists("RedText").Should().BeTrue();
    }

    [TestMethod]
    public void LoadCustomMod_AssetFilePaths_AreFoundByTheirPathAndOpenedFromDisk()
    {
        // arrange
        string directory = CreateTempDirectory();

        try
        {
            string filePath = Path.Combine(directory, "image.dds");
            File.WriteAllText(filePath, "dds");

            string relativePath = Path.GetRelativePath(Directory.GetCurrentDirectory(), filePath);

            ManualModLoader manualModLoader = new ManualModLoader(ModName)
                .AddAssetFilePaths([relativePath, Path.Join("Assets", "Textures", "Missing.dds")]);

            // act
            _heroesLoader.LoadCustomMod(manualModLoader);

            // assert
            _heroesLoader.StormCatalog.AssetFileExists("assets/textures/missing.dds").Should().BeTrue();
            _heroesLoader.StormCatalog.TryGetAssetFile(relativePath.ToUpperInvariant(), out StormFile? stormFile).Should().BeTrue();
            stormFile!.RelativePath.Should().Be(relativePath);
            stormFile.FullPath.Should().Be(filePath);

            using StreamReader reader = new(_heroesLoader.GetFile(stormFile));
            reader.ReadToEnd().Should().Be("dds");
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [TestMethod]
    public void LoadCustomMod_LayoutFilePaths_AreFoundByTheirPath()
    {
        // arrange
        ManualModLoader manualModLoader = new ManualModLoader(ModName)
            .AddLayoutFilePaths(["TestLayoutFiles/AlteracValley_Loading.StormLayout"]);

        // act
        _heroesLoader.LoadCustomMod(manualModLoader);

        // assert
        _heroesLoader.StormCatalog.StormLayoutFileExists("testlayoutfiles\\alteracvalley_loading.stormlayout").Should().BeTrue();
        _heroesLoader.StormCatalog.GetStormLayoutFile("TestLayoutFiles/AlteracValley_Loading.StormLayout").FullPath
            .Should().Be(Path.GetFullPath("TestLayoutFiles/AlteracValley_Loading.StormLayout"));
    }

    [TestMethod]
    public void LoadCustomMod_StormMaps_AreFoundByTheMapMethods()
    {
        // arrange
        StormMap stormMap = CreateStormMap("Alterac Pass");

        ManualModLoader manualModLoader = new ManualModLoader(ModName)
            .AddStormMaps([stormMap, CreateStormMap("Battlefield of Eternity"), CreateStormMap(" ")]);

        // act
        _heroesLoader.LoadCustomMod(manualModLoader);

        // assert
        _heroesLoader.GetMapTitles().Should().Equal("Alterac Pass", "Battlefield of Eternity");
        _heroesLoader.StormMapExists("alterac pass").Should().BeTrue();
        _heroesLoader.GetStormMap("Alterac Pass").Should().BeEquivalentTo(stormMap);
    }

    [TestMethod]
    public void LoadCustomMod_StormMapIsAnMpqFile_FileMethodsReadItRelativeToTheRootDirectory()
    {
        // arrange
        string s2maFilePath = Path.GetRelativePath(Directory.GetCurrentDirectory(), Path.Combine("TestFiles", "DepotCache", "8d554.s2ma"));

        ManualModLoader manualModLoader = new ManualModLoader(ModName)
            .AddStormMaps([CreateStormMap("Volskaya Foundry", s2maFilePath)]);

        _heroesLoader.LoadCustomMod(manualModLoader);

        // act
        StormMap loadedStormMap = _heroesLoader.GetStormMap("Volskaya Foundry");

        // assert
        _heroesLoader.FileExists(loadedStormMap.S2MAFilePath).Should().BeTrue();
        _heroesLoader.FileExists(loadedStormMap.S2MAFilePath, "documentinfo").Should().BeTrue();
    }

    [TestMethod]
    public void UnloadCustomMods_ModsLoaded_RemovesAllTheirData()
    {
        // arrange
        ManualModLoader manualModLoader = new ManualModLoader(ModName)
            .AddElements("""<CUnit id="HeroAbathur" />""")
            .AddElements("""<CAbilEffectTarget id="AbathurAbil" />""")
            .AddGameStrings(["Unit/Name/HeroAbathur=Abathur"], StormLocale.ENUS)
            .AddAssetTexts(["UI/Image=image.dds"])
            .AddAssetFilePaths(["assets/image.dds"])
            .AddStormMaps([CreateStormMap("Alterac Pass")]);

        _heroesLoader.LoadGameStrings();
        _heroesLoader.LoadCustomMod(manualModLoader);

        // act
        bool result = _heroesLoader.UnloadCustomMods();

        // assert
        result.Should().BeTrue();
        _heroesLoader.StormCatalog.ElementExists("Unit", "HeroAbathur").Should().BeFalse();
        _heroesLoader.StormCatalog.TryGetAbilLink("AbathurAbil", out _).Should().BeFalse();
        _heroesLoader.StormCatalog.GameStringExists("Unit/Name/HeroAbathur").Should().BeFalse();
        _heroesLoader.StormCatalog.AssetStringExists("UI/Image").Should().BeFalse();
        _heroesLoader.StormCatalog.AssetFileExists("assets/image.dds").Should().BeFalse();
        _heroesLoader.GetMapTitles().Should().BeEmpty();
        _heroesLoader.GetLoadedStormModContainers().Should().BeEmpty();
        _heroesLoader.GameStringsLocale.Should().Be(StormLocale.ENUS);
    }

    [TestMethod]
    public void UnloadCustomMods_NoneLoaded_ReturnsFalse()
    {
        // act
        bool result = _heroesLoader.UnloadCustomMods();

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public void UnloadCustomMods_ThenLoadAgain_ModIsLoaded()
    {
        // arrange
        ManualModLoader manualModLoader = new ManualModLoader(ModName).AddElements("""<CUnit id="HeroAbathur" />""");

        _heroesLoader.LoadCustomMod(manualModLoader);
        _heroesLoader.UnloadCustomMods();

        // act
        _heroesLoader.LoadCustomMod(manualModLoader);

        // assert
        _heroesLoader.StormCatalog.ElementExists("Unit", "HeroAbathur").Should().BeTrue();
        _heroesLoader.GetLoadedStormModContainers().Should().ContainSingle();
    }

    [TestMethod]
    public void LoadMapMod_LoadedMapAgain_DoesNotReloadIt()
    {
        // arrange
        _heroesLoader.LoadCustomMod(new ManualModLoader(ModName).AddStormMaps([CreateStormMap("Alterac Pass", "maps/first.s2ma")]));
        _heroesLoader.LoadMapMod("Alterac Pass");
        StormModContainer mapContainer = GetMapContainer();

        // act
        _heroesLoader.LoadMapMod("alterac pass");

        // assert
        GetMapContainer().Should().BeSameAs(mapContainer);
        _heroesLoader.LoadedMapTitle.Should().Be("Alterac Pass");
    }

    [TestMethod]
    public void LoadMapMod_CustomMapWithTheLoadedMapsTitleLoadedSince_LoadsTheNewMap()
    {
        // arrange
        _heroesLoader.LoadCustomMod(new ManualModLoader(ModName).AddStormMaps([CreateStormMap("Alterac Pass", "maps/first.s2ma")]));
        _heroesLoader.LoadMapMod("Alterac Pass");
        StormModContainer firstMapContainer = GetMapContainer();

        // a later custom map with the same title replaces the first one in the lookups
        StormMap secondStormMap = CreateStormMap("Alterac Pass", "maps/second.s2ma");
        _heroesLoader.LoadCustomMod(new ManualModLoader("second").AddStormMaps([secondStormMap]));

        // act
        _heroesLoader.LoadMapMod("Alterac Pass");

        // assert
        StormModContainer secondMapContainer = GetMapContainer();
        secondMapContainer.Should().NotBeSameAs(firstMapContainer);
        _heroesLoader.GetLoadedStormMapDependencies().Should().ContainSingle().Which.RelativePath.Should().Contain("second");
        _heroesLoader.GetStormMap("Alterac Pass").S2MAFilePath.Should().Be(secondStormMap.S2MAFilePath);
        _heroesLoader.LoadedMapTitle.Should().Be("Alterac Pass");
    }

    [TestMethod]
    public void TryLoadMapMod_CustomMapWithTheLoadedMapsTitleLoadedSince_LoadsTheNewMapAndReloadsGameStrings()
    {
        // arrange
        _heroesLoader.LoadGameStrings(StormLocale.ENUS);
        _heroesLoader.LoadCustomMod(new ManualModLoader(ModName).AddStormMaps([CreateStormMap("Alterac Pass", "maps/first.s2ma")]));
        _heroesLoader.LoadMapMod("Alterac Pass");
        StormModContainer firstMapContainer = GetMapContainer();

        _heroesLoader.LoadCustomMod(new ManualModLoader("second").AddStormMaps([CreateStormMap("Alterac Pass", "maps/second.s2ma")]));

        // act
        bool result = _heroesLoader.TryLoadMapMod("Alterac Pass");

        // assert
        result.Should().BeTrue();
        GetMapContainer().Should().NotBeSameAs(firstMapContainer);
        _heroesLoader.GetLoadedStormMapDependencies().Should().ContainSingle().Which.RelativePath.Should().Contain("second");
        _heroesLoader.GameStringsLocale.Should().Be(StormLocale.ENUS);
    }

    [TestMethod]
    public void LoadMapMod_LoadedCustomMapsModUnloadedAndNoOtherMapHasTheTitle_KeepsTheLoadedMap()
    {
        // arrange
        _heroesLoader.LoadCustomMod(new ManualModLoader(ModName).AddStormMaps([CreateStormMap("Alterac Pass", "maps/first.s2ma")]));
        _heroesLoader.LoadMapMod("Alterac Pass");
        StormModContainer mapContainer = GetMapContainer();

        _heroesLoader.UnloadCustomMods();

        // act
        bool result = _heroesLoader.TryLoadMapMod("Alterac Pass");

        // assert
        result.Should().BeTrue();
        GetMapContainer().Should().BeSameAs(mapContainer);
        _heroesLoader.LoadedMapTitle.Should().Be("Alterac Pass");
    }

    [TestMethod]
    public void LoadCustomMod_Null_ThrowsArgumentNullException()
    {
        // act
        Action act = () => _heroesLoader.LoadCustomMod(null!);

        // assert
        act.Should().Throw<ArgumentNullException>();
    }

    private static StormMap CreateStormMap(string name, string s2maFilePath = "maps/test.s2ma") => new()
    {
        Name = name,
        NameByLocale = new Dictionary<StormLocale, string>() { [StormLocale.ENUS] = name },
        MapId = $"{name}Id",
        MapLink = $"{name}Link",
        MapSize = (256, 216),
        ReplayPreviewImagePath = "Assets/Textures/preview.dds",
        LoadingScreenImagePath = "Assets/Textures/loading.dds",
        LayoutFilePath = "TestLayoutFiles/Loading.StormLayout",
        LayoutLoadingScreenFrame = "ScreenMapLoading",
        S2MAFilePath = s2maFilePath,
        S2MVFilePath = "maps/test.s2mv",
    };

    private static string CreateTempDirectory()
    {
        string directory = Path.Combine(Path.GetTempPath(), nameof(HeroesLoaderCustomModTests), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);

        return directory;
    }

    // the container of the loaded map's own stormmod; a reloaded map has a new one
    private StormModContainer GetMapContainer() =>
        _heroesLoader.GetLoadedStormModContainers().Should().ContainSingle(container => container.StormModType == StormModType.Map).Which;
}
