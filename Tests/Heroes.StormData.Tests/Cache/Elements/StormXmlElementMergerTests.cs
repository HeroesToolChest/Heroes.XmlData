namespace Heroes.StormData.Cache.Elements.Tests;

[TestClass]
public class StormXmlElementMergerTests
{
    [TestMethod]
    public void GetMerged_NoElements_ReturnsNull()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMerged("ZagaraInfestApplyBuffBehavior", "Effect");

        // assert
        result.Should().BeNull();
    }

    [TestMethod]
    public void GetMerged_HasNoParentId_ReturnsMergedElement()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        DataStorage dataStorage = layeredDataStorage.GetDataStorage(StormModType.Custom);
        dataStorage.ElementCache.CatalogByClassElement.Dictionary.Add("Effect", "Effect");
        dataStorage.ElementCache.CatalogByClassElement.Dictionary.Add("EffectApplyBehavior", "Effect");
        dataStorage.ElementCache.StormXmlElementByClassElement.Dictionary.Add("Effect", XmlReaderHelper.GetStormXmlElement(
            """
            <CEffect default="1">
              <Chance value="1" />
            </CEffect>
            """,
            layeredDataStorage));
        dataStorage.ElementCache.StormXmlElementByClassElement.Dictionary.Add("EffectApplyBehavior", XmlReaderHelper.GetStormXmlElement(
            """
            <CEffectApplyBehavior default="1">
              <Behavior value="##id##" />
              <ValidatorArray value="##id##TargetFilters" />
            </CEffectApplyBehavior>
            """,
            layeredDataStorage));

        Dictionary<string, StormXmlElement> newStormXmlElementById = new(StringComparer.Ordinal)
        {
            {
                "ZagaraInfestApplyBuffBehavior",
                XmlReaderHelper.GetStormXmlElement(
                    """
                    <CEffectApplyBehavior id="ZagaraInfestApplyBuffBehavior">
                      <ValidatorArray index="0" value="IsRangedMinion" />
                    </CEffectApplyBehavior>
                    """,
                    layeredDataStorage)
            },
        };
        dataStorage.ElementCache.StormXmlElementsByIdByCatalog.Dictionary.Add("Effect", newStormXmlElementById.GetAlternateLookup<ReadOnlySpan<char>>());

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMerged("ZagaraInfestApplyBuffBehavior", "Effect");

        // assert
        result.Should().NotBeNull();
        result.ElementName.Should().Be("EffectApplyBehavior");
        result.StormFiles.Should().HaveCount(3);
        result.Members["Behavior"].Value.GetString().Should().Be("ZagaraInfestApplyBuffBehavior");
    }

    [TestMethod]
    public void GetMerged_OnlyParentElement_ReturnsStormXmlElement()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        DataStorage dataStorage = layeredDataStorage.GetDataStorage(StormModType.Custom);
        dataStorage.ElementCache.CatalogByClassElement.Dictionary.Add("EffectModifyTokenCount", "Effect");

        Dictionary<string, StormXmlElement> newStormXmlElementById = new(StringComparer.Ordinal)
        {
            {
                "BaseEffectModifyTokenCount",
                XmlReaderHelper.GetStormXmlElement(
                    """
                    <CEffectModifyTokenCount default="1" id="BaseEffectModifyTokenCount">
                      <Value value="1" />
                    </CEffectModifyTokenCount>
                    """,
                    layeredDataStorage)
            },
            {
                "KelThuzadMasterOfTheColdDarkModifyToken",
                XmlReaderHelper.GetStormXmlElement(
                    """
                    <CEffectModifyTokenCount id="KelThuzadMasterOfTheColdDarkModifyToken" parent="BaseEffectModifyTokenCount">
                      <ValidatorArray value="TargetIsHero" />
                    </CEffectModifyTokenCount>
                    """,
                    layeredDataStorage)
            },
        };
        dataStorage.ElementCache.StormXmlElementsByIdByCatalog.Dictionary.Add("Effect", newStormXmlElementById.GetAlternateLookup<ReadOnlySpan<char>>());

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMerged("KelThuzadMasterOfTheColdDarkModifyToken", "Effect");

        // assert
        result.Should().NotBeNull();
        result.ElementName.Should().Be("EffectModifyTokenCount");
        result.StormFiles.Should().HaveCount(2);
    }

    [TestMethod]
    public void GetMerged_HasParentIdButNotFound_ReturnsStormXmlElement()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        DataStorage dataStorage = layeredDataStorage.GetDataStorage(StormModType.Custom);
        dataStorage.ElementCache.CatalogByClassElement.Dictionary.Add("EffectModifyTokenCount", "Effect");

        Dictionary<string, StormXmlElement> newStormXmlElementById = new(StringComparer.Ordinal)
        {
            {
                "KelThuzadMasterOfTheColdDarkModifyToken",
                XmlReaderHelper.GetStormXmlElement(
                    """
                    <CEffectModifyTokenCount id="KelThuzadMasterOfTheColdDarkModifyToken" parent="BaseEffectModifyTokenCount">
                      <ValidatorArray value="TargetIsHero" />
                    </CEffectModifyTokenCount>
                    """,
                    layeredDataStorage)
            },
        };
        dataStorage.ElementCache.StormXmlElementsByIdByCatalog.Dictionary.Add("Effect", newStormXmlElementById.GetAlternateLookup<ReadOnlySpan<char>>());

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMerged("KelThuzadMasterOfTheColdDarkModifyToken", "Effect");

        // assert
        result.Should().NotBeNull();
        result.ElementName.Should().Be("EffectModifyTokenCount");
        result.StormFiles.Should().ContainSingle();
    }

    [TestMethod]
    public void GetMerged_BaseElementSameAsElementNoId_ShouldNotHaveDuplicate()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        DataStorage dataStorage = layeredDataStorage.GetDataStorage(StormModType.Custom);
        dataStorage.ElementCache.CatalogByClassElement.Dictionary.Add("Unit", "Unit");

        StormXmlElement baseElement = XmlReaderHelper.GetStormXmlElement(
            """
            <CUnit default="1">
              <Name value="Unit/Name/##id##" />
            </CUnit>
            """,
            layeredDataStorage);

        baseElement.Merge(XmlReaderHelper.GetStormXmlElement(
            """
            <CUnit default="1">
              <TauntDoesntStopUnit index="Cheer" value="1" />
            </CUnit>
            """,
            layeredDataStorage));

        dataStorage.ElementCache.StormXmlElementByClassElement.Dictionary.Add("Unit", baseElement);

        Dictionary<string, StormXmlElement> newStormXmlElementById = new(StringComparer.Ordinal)
        {
            {
                "StormBasicHeroicUnit",
                XmlReaderHelper.GetStormXmlElement(
                    """
                    <CUnit default="1" id="StormBasicHeroicUnit">
                      <FlagArray index="Unclickable" value="0" />
                    </CUnit>
                    """,
                    layeredDataStorage)
            },
        };
        dataStorage.ElementCache.StormXmlElementsByIdByCatalog.Dictionary.Add("Unit", newStormXmlElementById.GetAlternateLookup<ReadOnlySpan<char>>());

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMerged("StormBasicHeroicUnit", "Unit");

        // assert
        result.Should().NotBeNull();
        result.ElementName.Should().Be("Unit");
        result.StormFiles.Should().HaveCount(3);
        result.Members["Name"].Value.GetString().Should().Be("Unit/Name/StormBasicHeroicUnit");
    }

    [TestMethod]
    public void GetMerged_BaseElementHasAParentIdThatIsSameAsId_ShouldReturnAllProperties()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        DataStorage dataStorage = layeredDataStorage.GetDataStorage(StormModType.Custom);
        dataStorage.ElementCache.CatalogByClassElement.Dictionary.Add("LootChest", "LootChest");

        StormXmlElement baseElement = XmlReaderHelper.GetStormXmlElement(
            """
            <CLootChest default="1" id="LootChestChristmas2018Common" parent="LootChestChristmas2018Parent">
              <Other value="10" />
              <MaxRerolls value="2" />
            </CLootChest>
            """,
            layeredDataStorage);

        baseElement.Merge(XmlReaderHelper.GetStormXmlElement(
            """
            <CLootChest id="LootChestChristmas2018Common" parent="LootChestChristmas2018Common">
              <MaxRerolls value="3" />
            </CLootChest>
            """,
            layeredDataStorage));

        Dictionary<string, StormXmlElement> newStormXmlElementById = new(StringComparer.Ordinal)
        {
            {
                "BaseLootChest",
                XmlReaderHelper.GetStormXmlElement(
                    """
                    <CLootChest default="1" id="BaseLootChest">
                      <Name value="LootChest/Name/##id##" />
                      <HyperlinkId value="##id##" />
                      <MaxRerolls value="5" />
                      <TypeDescription value="LootChestCommon" />
                    </CLootChest>
                    """,
                    layeredDataStorage)
            },
            {
                "LootChestChristmas2018Parent",
                XmlReaderHelper.GetStormXmlElement(
                    """
                    <CLootChest default="1" id="LootChestChristmas2018Parent" parent="BaseLootChest">
                      <TypeDescription value="LootChestChristmas2018Common" />
                      <EventName value="Toys18" />
                    </CLootChest>
                    """,
                    layeredDataStorage)
            },
            {
                "LootChestChristmas2018Common", baseElement
            },
        };
        dataStorage.ElementCache.StormXmlElementsByIdByCatalog.Dictionary.Add("LootChest", newStormXmlElementById.GetAlternateLookup<ReadOnlySpan<char>>());

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMerged("LootChestChristmas2018Common", "LootChest");

        // assert
        result.Should().NotBeNull();
        result.ElementName.Should().Be("LootChest");
        result.StormFiles.Should().HaveCount(4);
        result.Members["Name"].Value.GetString().Should().Be("LootChest/Name/LootChestChristmas2018Common");
        result.Members["id"].Value.GetString().Should().Be("LootChestChristmas2018Common");
        result.Id.Should().Be("LootChestChristmas2018Common");
        result.Parent.Should().Be("LootChestChristmas2018Parent");
        result.Members["parent"].Value.GetString().Should().Be("LootChestChristmas2018Parent");
        result.Members["MaxRerolls"].Value.GetInt32().Should().Be(3);
        result.Members["EventName"].Value.GetString().Should().Be("Toys18");
    }

    [TestMethod]
    public void GetMerged_HasProcessingInstructions_ShouldReturnCorrectValues()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        DataStorage dataStorage = layeredDataStorage.GetDataStorage(StormModType.Custom);
        dataStorage.ElementCache.CatalogByClassElement.Dictionary.Add("ActorRange", "ActorRange");

        Dictionary<string, StormXmlElement> newStormXmlElementById = new(StringComparer.Ordinal)
        {
            {
                "RangeAbil",
                XmlReaderHelper.GetStormXmlElement(
                    """
                    <CActorRange default="1" id="RangeAbil">
                      <?token id="abil" type="CAbilLink"?>
                      <Abil Link="##abil##" />
                      <On Terms="Abil.##abil##.TargetOn" Send="Create" />
                      <On Terms="Abil.##abil##.TargetOff" Send="Destroy" />
                      <On Terms="Abil.##abil##.ButtonHoverOn" Send="Create" />
                      <On Terms="Abil.##abil##.ButtonHoverOff" Send="Destroy" />
                      <Flags index="SuppressSaveLoad" value="1" />
                    </CActorRange>
                    """,
                    layeredDataStorage)
            },
        };
        dataStorage.ElementCache.StormXmlElementsByIdByCatalog.Dictionary.Add("ActorRange", newStormXmlElementById.GetAlternateLookup<ReadOnlySpan<char>>());

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMerged("RangeAbil", "ActorRange");

        // assert
        result.Should().NotBeNull();
        result.ElementName.Should().Be("ActorRange");
        result.Members["Abil"].ByMember["Link"].Value.GetString().Should().BeEmpty();
        result.Members["On"].ByIndex["0"]["Terms"].Value.GetString().Should().Be("Abil..TargetOn");
    }

    [TestMethod]
    public void GetMerged_HasProcessingInstructionsWithReplacement_ShouldReturnCorrectValues()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        DataStorage dataStorage = layeredDataStorage.GetDataStorage(StormModType.Custom);
        dataStorage.ElementCache.CatalogByClassElement.Dictionary.Add("VoiceLine", "VoiceLine");

        dataStorage.ElementCache.StormXmlElementByClassElement.Dictionary.Add("VoiceLine", XmlReaderHelper.GetStormXmlElement(
            """
            <CVoiceLine default="1">
              <Name value="VoiceLine/Name/##id##" />
              <SortName value="VoiceLine/SortName/##id##" />
              <Description value="VoiceLine/Description/##id##" />
              <ReleaseDate>
                <Month value="1" />
                <Day value="1" />
                <Year value="2014" />
              </ReleaseDate>
              <AttributeId value="TODO" />
              <ProductId value="11089" />
              <LootChestRewardCutsceneFile value="Cutscenes/UI_LootChest_Reward_BG.StormCutscene" />
              <TileCutsceneFile value="Cutscenes/UI_LootChest_Reward_BG.StormCutscene" />
            </CVoiceLine>
            """,
            layeredDataStorage));

        Dictionary<string, StormXmlElement> newStormXmlElementById = new(StringComparer.Ordinal)
        {
            {
                "StormVoiceLineCommonBase",
                XmlReaderHelper.GetStormXmlElement(
                    """
                    <CVoiceLine default="1" id="StormVoiceLineCommonBase">
                      <?token id="heroid" type="CHeroLink" value="Bogus"?>
                      <Hero value="##heroid##" />
                      <TileTexture value="Assets\Textures\Storm_UI_Voice_##heroid##.dds" />
                    </CVoiceLine>
                    """,
                    layeredDataStorage)
            },
            {
                "StormVoiceLine01Common",
                XmlReaderHelper.GetStormXmlElement(
                    """
                    <CVoiceLine default="1" id="StormVoiceLine01Common" parent="StormVoiceLineCommonBase">
                      <Flags index="FreePlay" value="1" />
                      <HyperlinkId value="##heroid##VoiceLine01" />
                      <ProductId value="0" />
                    </CVoiceLine>
                    """,
                    layeredDataStorage)
            },
            {
                "Abathur_VoiceLine01Common",
                XmlReaderHelper.GetStormXmlElement(
                    """
                    <CVoiceLine default="1" id="Abathur_VoiceLine01Common" parent="StormVoiceLine01Common">
                      <?token id="heroid" type="CHeroLink" value="Abathur"?>
                      <AttributeId value="AB01" />
                      <Sound value="AbathurHero_VoiceLineOne" />
                    </CVoiceLine>
                    """,
                    layeredDataStorage)
            },
        };
        dataStorage.ElementCache.StormXmlElementsByIdByCatalog.Dictionary.Add("VoiceLine", newStormXmlElementById.GetAlternateLookup<ReadOnlySpan<char>>());

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMerged("Abathur_VoiceLine01Common", "VoiceLine");

        // assert
        result.Should().NotBeNull();
        result.ElementName.Should().Be("VoiceLine");
        result.Members["HyperlinkId"].Value.GetString().Should().Be("AbathurVoiceLine01");
        result.Members["Hero"].Value.GetString().Should().Be("Abathur");
        result.Members["TileTexture"].Value.GetString().Should().Be("Assets\\Textures\\Storm_UI_Voice_Abathur.dds");
        result.Members["ReleaseDate"].ByMember["Month"].Value.GetInt32().Should().Be(1);
        result.Members["Description"].Value.GetString().Should().Be("VoiceLine/Description/Abathur_VoiceLine01Common");
    }

    [TestMethod]
    public void GetMerged_ParentIsNotDefault_InheritedIdTokenUsesParentId()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = CreateSummonMountButtonsStorage(
            """
            <CButton id="AmazonWarTravelerSummonMount" parent="SummonMount">
              <SimpleDisplayText value="Button/SimpleDisplayText/##id##" />
            </CButton>
            """);

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMerged("AmazonWarTravelerSummonMount", "Button");

        // assert - the tooltip is set up in SummonMount, the first element that is not a default element, while the child's own value uses its id
        result.Should().NotBeNull();
        result.Id.Should().Be("AmazonWarTravelerSummonMount");
        result.Members["Tooltip"].Value.GetString().Should().Be("Button/Tooltip/SummonMount");
        result.Members["Tooltip"].Value.RawValue.Should().Be("Button/Tooltip/##id##");
        result.Members["SimpleDisplayText"].Value.GetString().Should().Be("Button/SimpleDisplayText/AmazonWarTravelerSummonMount");
    }

    [TestMethod]
    public void GetMerged_ParentIsNotDefault_ParentItselfUsesItsOwnId()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = CreateSummonMountButtonsStorage(
            """
            <CButton id="AmazonWarTravelerSummonMount" parent="SummonMount" />
            """);

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMerged("SummonMount", "Button");

        // assert
        result.Should().NotBeNull();
        result.Members["Tooltip"].Value.GetString().Should().Be("Button/Tooltip/SummonMount");
    }

    [TestMethod]
    public void GetMerged_ChildOfNonDefaultParentSetsIdTokenValueAgain_UsesChildId()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = CreateSummonMountButtonsStorage(
            """
            <CButton id="AmazonWarTravelerSummonMount" parent="SummonMount">
              <Tooltip value="Button/Tooltip/##id##" />
            </CButton>
            """);

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMerged("AmazonWarTravelerSummonMount", "Button");

        // assert
        result.Should().NotBeNull();
        result.Members["Tooltip"].Value.GetString().Should().Be("Button/Tooltip/AmazonWarTravelerSummonMount");
    }

    [TestMethod]
    public void GetMerged_ChainOfNonDefaultElements_IdTokenUsesFirstNonDefaultElement()
    {
        // arrange - the grandchild inherits the tooltip through SummonMount, then the child
        LayeredDataStorage layeredDataStorage = CreateSummonMountButtonsStorage(
            """
            <CButton id="AmazonWarTravelerSummonMount" parent="SummonMount" />
            """,
            """
            <CButton id="AmazonWarTravelerSummonMountVariation" parent="AmazonWarTravelerSummonMount" />
            """);

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMerged("AmazonWarTravelerSummonMountVariation", "Button");

        // assert
        result.Should().NotBeNull();
        result.Members["Tooltip"].Value.GetString().Should().Be("Button/Tooltip/SummonMount");
    }

    [TestMethod]
    public void GetMerged_ParentIsNotDefault_TokenUsesChildTokenValue()
    {
        // arrange - only ##id## is kept from the non-default parent, a <?token?> value is the last one set
        LayeredDataStorage layeredDataStorage = new();

        DataStorage dataStorage = layeredDataStorage.GetDataStorage(StormModType.Custom);
        dataStorage.ElementCache.CatalogByClassElement.Dictionary.Add("VoiceLine", "VoiceLine");

        dataStorage.ElementCache.StormXmlElementByClassElement.Dictionary.Add("VoiceLine", XmlReaderHelper.GetStormXmlElement(
            """
            <CVoiceLine default="1">
              <?token id="heroid" type="CHeroLink" value="Bogus"?>
              <Hero value="##heroid##" />
              <Name value="VoiceLine/Name/##id##/##heroid##" />
            </CVoiceLine>
            """,
            layeredDataStorage));

        Dictionary<string, StormXmlElement> newStormXmlElementById = new(StringComparer.Ordinal)
        {
            {
                "ParentVoiceLine",
                XmlReaderHelper.GetStormXmlElement(
                    """
                    <CVoiceLine id="ParentVoiceLine">
                      <?token id="heroid" type="CHeroLink" value="Abathur"?>
                    </CVoiceLine>
                    """,
                    layeredDataStorage)
            },
            {
                "ChildVoiceLine",
                XmlReaderHelper.GetStormXmlElement(
                    """
                    <CVoiceLine id="ChildVoiceLine" parent="ParentVoiceLine">
                      <?token id="heroid" type="CHeroLink" value="Alarak"?>
                    </CVoiceLine>
                    """,
                    layeredDataStorage)
            },
        };
        dataStorage.ElementCache.StormXmlElementsByIdByCatalog.Dictionary.Add("VoiceLine", newStormXmlElementById.GetAlternateLookup<ReadOnlySpan<char>>());

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMerged("ChildVoiceLine", "VoiceLine");

        // assert
        result.Should().NotBeNull();
        result.Members["Hero"].Value.GetString().Should().Be("Alarak");
        result.Members["Name"].Value.GetString().Should().Be("VoiceLine/Name/ParentVoiceLine/Alarak");
    }

    [TestMethod]
    public void GetMerged_ChildMergedIntoParent_DoesNotModifyStoredParent()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        DataStorage dataStorage = layeredDataStorage.GetDataStorage(StormModType.Custom);
        dataStorage.AddElementWithId(
            XmlReaderHelper.GetStormXmlElement(
                """
                <CEffectEnumArea id="ParentSearch">
                  <AreaArray>
                    <RectangleWidth value="1" />
                  </AreaArray>
                </CEffectEnumArea>
                """),
            "Effect");
        dataStorage.AddElementWithId(
            XmlReaderHelper.GetStormXmlElement(
                """
                <CEffectEnumArea id="ChildSearch" parent="ParentSearch">
                  <AreaArray index="0">
                    <RectangleWidth value="1.35" />
                  </AreaArray>
                </CEffectEnumArea>
                """),
            "Effect");

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? child = stormXmlElementMerger.GetMerged("ChildSearch", "Effect");
        StormXmlElement? parent = stormXmlElementMerger.GetMerged("ParentSearch", "Effect");

        // assert
        child.Should().NotBeNull();
        parent.Should().NotBeNull();
        child.Members["AreaArray"].ByIndex[0]["RectangleWidth"].Value.GetString().Should().Be("1.35");
        parent.Members["AreaArray"].ByIndex[0]["RectangleWidth"].Value.GetString().Should().Be("1");
    }

    [TestMethod]
    public void GetMerged_ParentInMultipleLayers_DoesNotModifyStoredLayerElements()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        StormXmlElement baseParent = XmlReaderHelper.GetStormXmlElement(
            """
            <CEffectEnumArea id="ParentSearch">
              <AreaArray>
                <RectangleWidth value="1" />
                <RectangleHeight value="6" />
              </AreaArray>
            </CEffectEnumArea>
            """);
        StormXmlElement customParent = XmlReaderHelper.GetStormXmlElement(
            """
            <CEffectEnumArea id="ParentSearch">
              <AreaArray index="0">
                <RectangleHeight value="7" />
              </AreaArray>
            </CEffectEnumArea>
            """);

        layeredDataStorage.GetDataStorage(StormModType.Base).AddElementWithId(baseParent, "Effect");
        layeredDataStorage.GetDataStorage(StormModType.Custom).AddElementWithId(customParent, "Effect");
        layeredDataStorage.GetDataStorage(StormModType.Custom).AddElementWithId(
            XmlReaderHelper.GetStormXmlElement(
                """
                <CEffectEnumArea id="ChildSearch" parent="ParentSearch">
                  <AreaArray index="0">
                    <RectangleWidth value="1.35" />
                  </AreaArray>
                </CEffectEnumArea>
                """),
            "Effect");

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? child = stormXmlElementMerger.GetMerged("ChildSearch", "Effect");

        // assert
        child.Should().NotBeNull();
        child.Members["AreaArray"].ByIndex[0]["RectangleWidth"].Value.GetString().Should().Be("1.35");
        child.Members["AreaArray"].ByIndex[0]["RectangleHeight"].Value.GetString().Should().Be("7");

        baseParent.Members["AreaArray"].ByIndex[0]["RectangleWidth"].Value.GetString().Should().Be("1");
        baseParent.Members["AreaArray"].ByIndex[0]["RectangleHeight"].Value.GetString().Should().Be("6");
        customParent.Members["AreaArray"].ByIndex[0].ContainsMember("RectangleWidth").Should().BeFalse();
        customParent.Members["AreaArray"].ByIndex[0]["RectangleHeight"].Value.GetString().Should().Be("7");
    }

    [TestMethod]
    public void GetMerged_ChildInHigherLayerHasIndexes_IndexesReferToArrayWithParentItems()
    {
        // arrange - like the indexes of LayoutButtons in a custom definition of a hero unit, which count the parent's buttons
        LayeredDataStorage layeredDataStorage = new();

        AddUnit(layeredDataStorage, StormModType.Base, """<CUnit id="ParentUnit"><AbilArray Link="Parent0" /><AbilArray Link="Parent1" /></CUnit>""");
        AddUnit(layeredDataStorage, StormModType.Base, """<CUnit id="ChildUnit" parent="ParentUnit"><AbilArray Link="Child2" /></CUnit>""");
        AddUnit(layeredDataStorage, StormModType.Custom, """<CUnit id="ChildUnit"><AbilArray index="0" Link="Custom0" /><AbilArray index="2" Link="Custom2" /></CUnit>""");

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMerged("ChildUnit", "Unit");

        // assert
        result.Should().NotBeNull();
        result.Id.Should().Be("ChildUnit");
        result.Parent.Should().Be("ParentUnit");
        GetLinks(result.Members["AbilArray"]).Should().Equal("Custom0", "Parent1", "Custom2");
    }

    [TestMethod]
    public void GetMerged_ChildDefinedTwiceInSameLayer_EachDefinitionIsMergedInOrderAfterParent()
    {
        // arrange - like two map mods (e.g. a map's dependency and the map) that define the same unit: the second one's index="0" is the parent's item,
        // not the item the first one added with no index
        LayeredDataStorage layeredDataStorage = new();

        AddUnit(layeredDataStorage, StormModType.Base, """<CUnit id="ParentUnit"><AbilArray Link="Parent0" /><AbilArray Link="Parent1" /></CUnit>""");
        AddUnit(layeredDataStorage, StormModType.Map, """<CUnit id="ChildUnit" parent="ParentUnit"><AbilArray Link="Map2" /><Speed value="2" /></CUnit>""");
        AddUnit(layeredDataStorage, StormModType.Map, """<CUnit id="ChildUnit"><AbilArray index="0" Link="Map0" /></CUnit>""");

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMerged("ChildUnit", "Unit");

        // assert
        result.Should().NotBeNull();
        result.Id.Should().Be("ChildUnit");
        result.Parent.Should().Be("ParentUnit");
        result.Members["Speed"].Value.GetString().Should().Be("2");
        GetLinks(result.Members["AbilArray"]).Should().Equal("Map0", "Parent1", "Map2");
    }

    [TestMethod]
    public void GetMerged_ChildDefinedTwiceInSameLayer_CanBeMergedAgainWithTheSameResult()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        StormXmlElement secondDefinition = XmlReaderHelper.GetStormXmlElement("""<CUnit id="ChildUnit"><AbilArray index="0" Link="Map0" /></CUnit>""");

        AddUnit(layeredDataStorage, StormModType.Base, """<CUnit id="ParentUnit"><AbilArray Link="Parent0" /></CUnit>""");
        AddUnit(layeredDataStorage, StormModType.Map, """<CUnit id="ChildUnit" parent="ParentUnit"><AbilArray Link="Map1" /></CUnit>""");
        layeredDataStorage.GetDataStorage(StormModType.Map).AddElementWithId(secondDefinition, "Unit");

        // act
        StormXmlElement? first = new StormXmlElementMerger(layeredDataStorage.Elements).GetMerged("ChildUnit", "Unit");
        StormXmlElement? second = new StormXmlElementMerger(layeredDataStorage.Elements).GetMerged("ChildUnit", "Unit");

        // assert
        GetLinks(first!.Members["AbilArray"]).Should().Equal("Map0", "Map1");
        GetLinks(second!.Members["AbilArray"]).Should().Equal("Map0", "Map1");
        GetLinks(secondDefinition.Members["AbilArray"]).Should().Equal("Map0");
        first.StormFiles.Should().HaveCount(3);

        // the data storage's own element is still its definitions merged together, without the parent
        GetLinks(layeredDataStorage.Elements.GetStormXmlElementById("ChildUnit", "Unit")!.Members["AbilArray"]).Should().Equal("Map0");
    }

    [TestMethod]
    public void GetMerged_ChildInMapAndCustomLayers_MergesLayersInOrderAfterParent()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddUnit(layeredDataStorage, StormModType.Base, """<CUnit id="ParentUnit"><AbilArray Link="Parent0" /><Speed value="1" /></CUnit>""");
        AddUnit(layeredDataStorage, StormModType.Base, """<CUnit id="ChildUnit" parent="ParentUnit"><AbilArray Link="Child1" /><Speed value="2" /></CUnit>""");
        AddUnit(layeredDataStorage, StormModType.Map, """<CUnit id="ChildUnit"><AbilArray index="1" Link="Map1" /><AbilArray Link="Map2" /><Speed value="3" /></CUnit>""");
        AddUnit(layeredDataStorage, StormModType.Custom, """<CUnit id="ChildUnit"><AbilArray index="2" Link="Custom2" /></CUnit>""");

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMerged("ChildUnit", "Unit");

        // assert
        result.Should().NotBeNull();
        GetLinks(result.Members["AbilArray"]).Should().Equal("Parent0", "Map1", "Custom2");
        result.Members["Speed"].Value.GetString().Should().Be("3");
    }

    [TestMethod]
    public void GetMerged_ParentChangedInHigherLayer_ChildInheritsIt()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddUnit(layeredDataStorage, StormModType.Base, """<CUnit id="ParentUnit"><AbilArray Link="Parent0" /><Speed value="1" /></CUnit>""");
        AddUnit(layeredDataStorage, StormModType.Base, """<CUnit id="ChildUnit" parent="ParentUnit"><AbilArray Link="Child1" /></CUnit>""");
        AddUnit(layeredDataStorage, StormModType.Map, """<CUnit id="ParentUnit"><AbilArray index="0" Link="MapParent0" /><Speed value="4" /></CUnit>""");
        AddUnit(layeredDataStorage, StormModType.Custom, """<CUnit id="ChildUnit"><AbilArray index="1" Link="Custom1" /></CUnit>""");

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMerged("ChildUnit", "Unit");

        // assert
        result.Should().NotBeNull();
        GetLinks(result.Members["AbilArray"]).Should().Equal("MapParent0", "Custom1");
        result.Members["Speed"].Value.GetString().Should().Be("4");
    }

    [TestMethod]
    public void GetMerged_ParentChangedInHigherLayerOfChild_UsesTheNewParent()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddUnit(layeredDataStorage, StormModType.Base, """<CUnit id="ParentUnit"><AbilArray Link="Parent0" /></CUnit>""");
        AddUnit(layeredDataStorage, StormModType.Base, """<CUnit id="OtherParentUnit"><AbilArray Link="OtherParent0" /><AbilArray Link="OtherParent1" /></CUnit>""");
        AddUnit(layeredDataStorage, StormModType.Base, """<CUnit id="ChildUnit" parent="ParentUnit"><AbilArray Link="Child" /></CUnit>""");
        AddUnit(layeredDataStorage, StormModType.Custom, """<CUnit id="ChildUnit" parent="OtherParentUnit"><AbilArray index="1" Link="Custom1" /></CUnit>""");

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMerged("ChildUnit", "Unit");

        // assert
        result.Should().NotBeNull();
        result.Parent.Should().Be("OtherParentUnit");
        GetLinks(result.Members["AbilArray"]).Should().Equal("OtherParent0", "Custom1", "Child");
    }

    [TestMethod]
    public void GetMerged_ElementWithNoParentInHigherLayerHasIndex_IndexRefersToArrayWithDefaultElementItems()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddClassDefault(layeredDataStorage, "Unit", """<CUnit default="1"><AbilArray Link="Default0" /></CUnit>""");
        AddUnit(layeredDataStorage, StormModType.Base, """<CUnit id="HeroUnit"><AbilArray Link="Hero1" /></CUnit>""");
        AddUnit(layeredDataStorage, StormModType.Custom, """<CUnit id="HeroUnit"><AbilArray index="1" Link="Custom1" /></CUnit>""");

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMerged("HeroUnit", "Unit");

        // assert
        result.Should().NotBeNull();
        result.Id.Should().Be("HeroUnit");
        result.IsDefault.Should().BeFalse();
        GetLinks(result.Members["AbilArray"]).Should().Equal("Default0", "Custom1");
    }

    [TestMethod]
    public void GetMerged_ChildInMultipleLayers_DoesNotModifyStoredLayerElements()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        StormXmlElement baseChild = XmlReaderHelper.GetStormXmlElement("""<CUnit id="ChildUnit" parent="ParentUnit"><AbilArray Link="Child1" /></CUnit>""");
        StormXmlElement customChild = XmlReaderHelper.GetStormXmlElement("""<CUnit id="ChildUnit"><AbilArray index="1" Link="Custom1" /></CUnit>""");

        AddUnit(layeredDataStorage, StormModType.Base, """<CUnit id="ParentUnit"><AbilArray Link="Parent0" /></CUnit>""");
        layeredDataStorage.GetDataStorage(StormModType.Base).AddElementWithId(baseChild, "Unit");
        layeredDataStorage.GetDataStorage(StormModType.Custom).AddElementWithId(customChild, "Unit");

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        List<string?> customChildLinks = GetLinks(customChild.Members["AbilArray"]);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMerged("ChildUnit", "Unit");

        // assert
        result.Should().NotBeNull();
        GetLinks(result.Members["AbilArray"]).Should().Equal("Parent0", "Custom1");

        GetLinks(baseChild.Members["AbilArray"]).Should().Equal("Child1");
        baseChild.Parent.Should().Be("ParentUnit");
        GetLinks(customChild.Members["AbilArray"]).Should().Equal(customChildLinks);
        customChild.HasParent.Should().BeFalse();
    }

    [TestMethod]
    public void GetMerged_ChildOfDefaultElement_MembersHaveNoDefaultAttribute()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddClassDefault(layeredDataStorage, "Unit", """<CUnit default="1"><Speed value="1" /></CUnit>""");
        AddUnit(layeredDataStorage, StormModType.Base, """<CUnit id="HeroUnit" />""");

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMerged("HeroUnit", "Unit");

        // assert
        result.Should().NotBeNull();
        result.IsDefault.Should().BeFalse();
        result.Members.ContainsMember("default").Should().BeFalse();
        result.Members["Speed"].Value.GetString().Should().Be("1");
    }

    [TestMethod]
    public void GetMergedElementOfNoId_ClassHasBaseClassDefault_IncludesBaseClassDefaults()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = CreateEffectDefaultsStorage();
        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMergedElementOfNoId("EffectDamage");

        // assert - CEffectDamage's own value overrides CEffect's
        result.Should().NotBeNull();
        result.ElementName.Should().Be("EffectDamage");
        result.Members["Chance"].Value.RawValue.Should().Be("1");
        result.Members["Kind"].Value.RawValue.Should().Be("Basic");
        result.Members["Marker"].Value.RawValue.Should().Be("Damage");
    }

    [TestMethod]
    public void GetMergedElementOfNoId_BaseClass_ReturnsBaseClassDefault()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = CreateEffectDefaultsStorage();
        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMergedElementOfNoId("Effect");

        // assert
        result.Should().NotBeNull();
        result.ElementName.Should().Be("Effect");
        result.Members.ContainsMember("Kind").Should().BeFalse();
    }

    [TestMethod]
    public void GetMergedElementOfNoId_ClassHasNoDefault_ReturnsNull()
    {
        // arrange - the catalog's base class has a default, the class doesn't
        LayeredDataStorage layeredDataStorage = CreateEffectDefaultsStorage();
        layeredDataStorage.GetDataStorage(StormModType.Base).AddBaseClassCatalogName(XmlReaderHelper.GetStormXmlElement("<CEffectSet />"), "Effect");

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMergedElementOfNoId("EffectSet");

        // assert
        result.Should().BeNull();
    }

    [TestMethod]
    public void GetMergedElementOfNoId_ClassHasBaseClassDefault_DoesNotModifyStoredElements()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = CreateEffectDefaultsStorage();
        ElementCache elementCache = layeredDataStorage.GetDataStorage(StormModType.Base).ElementCache;
        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        stormXmlElementMerger.GetMergedElementOfNoId("EffectDamage");

        // assert
        elementCache.StormXmlElementByClassElement.Dictionary["Effect"].Members.ContainsMember("Kind").Should().BeFalse();
        elementCache.StormXmlElementByClassElement.Dictionary["EffectDamage"].Members.ContainsMember("Marker").Should().BeFalse();
    }

    [TestMethod]
    public void GetMergedElementOfNoId_IntermediateClassHasDefault_IncludesIntermediateDefaults()
    {
        // arrange - CValidatorUnitAbil derives from CValidatorUnit, which derives from CValidator
        LayeredDataStorage layeredDataStorage = CreateValidatorDefaultsStorage();
        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMergedElementOfNoId("ValidatorUnitAbil");

        // assert
        result.Should().NotBeNull();
        result.ElementName.Should().Be("ValidatorUnitAbil");
        result.Members["ResultFailed"].Value.RawValue.Should().Be("Error");
        result.Members["WhichUnit"].ByMember["Value"].Value.RawValue.Should().Be("Target");
        result.Members["ResultNoUnit"].Value.RawValue.Should().Be("MustTargetUnit");
        result.Members["AbilClass"].Value.RawValue.Should().Be("CAbilUnknown");
    }

    [TestMethod]
    public void GetMergedElementOfNoId_TwoIntermediateClasses_MoreDerivedOverridesLessDerived()
    {
        // arrange - CValidatorUnitOrderQueue -> CValidatorUnitOrder (WhichUnit Caster) -> CValidatorUnit (WhichUnit Target) -> CValidator
        LayeredDataStorage layeredDataStorage = CreateValidatorDefaultsStorage();
        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMergedElementOfNoId("ValidatorUnitOrderQueue");

        // assert
        result.Should().NotBeNull();
        result.Members["WhichUnit"].ByMember["Value"].Value.RawValue.Should().Be("Caster");
        result.Members["ResultNoUnit"].Value.RawValue.Should().Be("MustTargetUnit");
        result.Members["ResultFailed"].Value.RawValue.Should().Be("Error");
        result.Members["Target"].ByMember["Value"].Value.RawValue.Should().Be("Unknown");
        result.Members["Find"].Value.RawValue.Should().Be("1");
    }

    [TestMethod]
    public void GetMergedElementOfNoId_IntermediateClassHasNoDefault_SkipsIt()
    {
        // arrange - CValidatorUnitCompare has no default element, but CValidatorUnit does
        LayeredDataStorage layeredDataStorage = CreateValidatorDefaultsStorage();
        AddClassDefault(layeredDataStorage, "Validator", """<CValidatorUnitCompareField default="1"><Value value="0" /></CValidatorUnitCompareField>""");

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMergedElementOfNoId("ValidatorUnitCompareField");

        // assert
        result.Should().NotBeNull();
        result.Members["WhichUnit"].ByMember["Value"].Value.RawValue.Should().Be("Target");
        result.Members["Value"].Value.RawValue.Should().Be("0");
    }

    [TestMethod]
    public void GetMergedElementOfNoId_ClassNameStartNotAtCapitalLetter_IsNotABase()
    {
        // arrange - CValidatorUni is a class of the catalog whose name starts CValidatorUnitAbil's, but not up to a capital letter
        LayeredDataStorage layeredDataStorage = CreateValidatorDefaultsStorage();
        AddClassDefault(layeredDataStorage, "Validator", """<CValidatorUni default="1"><NotInherited value="1" /></CValidatorUni>""");

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMergedElementOfNoId("ValidatorUnitAbil");

        // assert
        result.Should().NotBeNull();
        result.Members.ContainsMember("NotInherited").Should().BeFalse();
    }

    [TestMethod]
    public void GetMergedElementOfNoId_ClassNameStartIsOtherCatalog_IsNotABase()
    {
        // arrange - CAchievement is the start of CAchievementTermTime's name, but is a different catalog than AchievementTerm
        LayeredDataStorage layeredDataStorage = new();
        AddClassDefault(layeredDataStorage, "Achievement", """<CAchievement default="1"><AchievementOnly value="1" /></CAchievement>""");
        AddClassDefault(layeredDataStorage, "AchievementTerm", """<CAchievementTerm default="1"><TermBase value="1" /></CAchievementTerm>""");
        AddClassDefault(layeredDataStorage, "AchievementTerm", """<CAchievementTermTime default="1"><Time value="30" /></CAchievementTermTime>""");

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMergedElementOfNoId("AchievementTermTime");

        // assert
        result.Should().NotBeNull();
        result.Members["TermBase"].Value.RawValue.Should().Be("1");
        result.Members["Time"].Value.RawValue.Should().Be("30");
        result.Members.ContainsMember("AchievementOnly").Should().BeFalse();
    }

    [TestMethod]
    public void GetMergedElementOfNoId_CatalogBaseClassIsNotStartOfName_IncludesBaseClassDefault()
    {
        // arrange - CRequirementEq is in the RequirementNode catalog, whose base class CRequirementNode is not the start of its name.
        // CRequirement is the start of its name, but is the Requirement catalog
        LayeredDataStorage layeredDataStorage = new();
        AddClassDefault(layeredDataStorage, "RequirementNode", """<CRequirementNode default="1"><Tooltip value="Node" /></CRequirementNode>""");
        AddClassDefault(layeredDataStorage, "Requirement", """<CRequirement default="1"><RequirementOnly value="1" /></CRequirement>""");
        AddClassDefault(layeredDataStorage, "RequirementNode", """<CRequirementEq default="1"><OperandArray index="0" value="A" /></CRequirementEq>""");

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMergedElementOfNoId("RequirementEq");

        // assert
        result.Should().NotBeNull();
        result.Members["Tooltip"].Value.RawValue.Should().Be("Node");
        result.Members.ContainsMember("OperandArray").Should().BeTrue();
        result.Members.ContainsMember("RequirementOnly").Should().BeFalse();
    }

    [TestMethod]
    public void GetMergedElementOfNoId_IntermediateClassDefaultInHigherLayer_IncludesIt()
    {
        // arrange - the map overrides the intermediate class's default
        LayeredDataStorage layeredDataStorage = CreateValidatorDefaultsStorage();
        layeredDataStorage.GetDataStorage(StormModType.Map).AddElementWithNoId(
            XmlReaderHelper.GetStormXmlElement("""<CValidatorUnit default="1"><WhichUnit Value="Source" /></CValidatorUnit>"""));

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMergedElementOfNoId("ValidatorUnitAbil");

        // assert
        result.Should().NotBeNull();
        result.Members["WhichUnit"].ByMember["Value"].Value.RawValue.Should().Be("Source");
        result.Members["ResultNoUnit"].Value.RawValue.Should().Be("MustTargetUnit");
    }

    [TestMethod]
    public void GetMergedElementOfNoId_IntermediateClassHasDefault_DoesNotModifyStoredElements()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = CreateValidatorDefaultsStorage();
        ElementCache elementCache = layeredDataStorage.GetDataStorage(StormModType.Base).ElementCache;
        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        stormXmlElementMerger.GetMergedElementOfNoId("ValidatorUnitOrderQueue");

        // assert
        elementCache.StormXmlElementByClassElement.Dictionary["Validator"].Members.ContainsMember("WhichUnit").Should().BeFalse();
        elementCache.StormXmlElementByClassElement.Dictionary["ValidatorUnit"].Members.ContainsMember("Target").Should().BeFalse();
        elementCache.StormXmlElementByClassElement.Dictionary["ValidatorUnitOrder"].Members.ContainsMember("Find").Should().BeFalse();
        elementCache.StormXmlElementByClassElement.Dictionary["ValidatorUnitOrderQueue"].Members.ContainsMember("ResultNoUnit").Should().BeFalse();
    }

    [TestMethod]
    public void GetMerged_ElementOfClassWithIntermediateDefault_IncludesIntermediateDefaults()
    {
        // arrange - like CasterHasMountAbility in the game data, an element with no parent
        LayeredDataStorage layeredDataStorage = CreateValidatorDefaultsStorage();
        layeredDataStorage.GetDataStorage(StormModType.Base).AddElementWithId(
            XmlReaderHelper.GetStormXmlElement("""<CValidatorUnitAbil id="CasterHasMountAbility"><Abil value="Mount" /></CValidatorUnitAbil>"""),
            "Validator");

        StormXmlElementMerger stormXmlElementMerger = new(layeredDataStorage.Elements);

        // act
        StormXmlElement? result = stormXmlElementMerger.GetMerged("CasterHasMountAbility", "Validator");

        // assert
        result.Should().NotBeNull();
        result.Id.Should().Be("CasterHasMountAbility");
        result.Members["Abil"].Value.RawValue.Should().Be("Mount");
        result.Members["AbilClass"].Value.RawValue.Should().Be("CAbilUnknown");
        result.Members["WhichUnit"].ByMember["Value"].Value.RawValue.Should().Be("Target");
        result.Members["ResultFailed"].Value.RawValue.Should().Be("Error");
    }

    // the CButton default element (Tooltip Button/Tooltip/##id##) and SummonMount, which is not a default element, as in the game data, then the given buttons, in the base layer
    private static LayeredDataStorage CreateSummonMountButtonsStorage(params string[] buttonXmls)
    {
        LayeredDataStorage layeredDataStorage = new();
        AddClassDefault(layeredDataStorage, "Button", """<CButton default="1"><Tooltip value="Button/Tooltip/##id##" /></CButton>""");

        DataStorage dataStorage = layeredDataStorage.GetDataStorage(StormModType.Base);
        dataStorage.AddElementWithId(XmlReaderHelper.GetStormXmlElement("""<CButton id="SummonMount" />"""), "Button");

        foreach (string buttonXml in buttonXmls)
            dataStorage.AddElementWithId(XmlReaderHelper.GetStormXmlElement(buttonXml), "Button");

        return layeredDataStorage;
    }

    // the validator classes and their default elements, as in core.stormmod's validatordata.xml
    private static LayeredDataStorage CreateValidatorDefaultsStorage()
    {
        LayeredDataStorage layeredDataStorage = new();

        AddClassDefault(layeredDataStorage, "Validator", """<CValidator default="1"><ResultFailed value="Error" /></CValidator>""");
        AddClassDefault(layeredDataStorage, "Validator", """<CValidatorUnit default="1"><ResultNoUnit value="MustTargetUnit" /><WhichUnit Value="Target" /><OtherUnit Value="Unknown" /></CValidatorUnit>""");
        AddClassDefault(layeredDataStorage, "Validator", """<CValidatorUnitAbil default="1"><AbilClass value="CAbilUnknown" /></CValidatorUnitAbil>""");
        AddClassDefault(layeredDataStorage, "Validator", """<CValidatorUnitOrder default="1"><WhichUnit Value="Caster" /><Target Value="Unknown" /></CValidatorUnitOrder>""");
        AddClassDefault(layeredDataStorage, "Validator", """<CValidatorUnitOrderQueue default="1"><Find value="1" /></CValidatorUnitOrderQueue>""");

        return layeredDataStorage;
    }

    // adds a CUnit element with an id to a layer, in the Unit catalog
    private static void AddUnit(LayeredDataStorage layeredDataStorage, StormModType stormModType, string xml)
    {
        layeredDataStorage.GetDataStorage(stormModType).AddElementWithId(XmlReaderHelper.GetStormXmlElement(xml), "Unit");
    }

    // the Link of each item of an array, in index order (null for an item with no Link)
    private static List<string?> GetLinks(StormXmlArray array)
    {
        return [.. array.GetIndexes().Select(index => array.ByIndex[index].TryGetMember("Link", out StormXmlArray? link) ? link.Value.GetString() : null)];
    }

    // adds a class's catalog name and its default element to the base layer, the same way loading an XML file does
    private static void AddClassDefault(LayeredDataStorage layeredDataStorage, string catalogName, string xml)
    {
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement(xml);
        DataStorage dataStorage = layeredDataStorage.GetDataStorage(StormModType.Base);

        dataStorage.AddBaseClassCatalogName(element, catalogName);
        dataStorage.AddElementWithNoId(element);
    }

    // CEffect (Chance 0.5, Marker Damage) as the Effect catalog's base class default, and CEffectDamage (Chance 1, Kind Basic), in the base layer
    private static LayeredDataStorage CreateEffectDefaultsStorage()
    {
        LayeredDataStorage layeredDataStorage = new();
        DataStorage dataStorage = layeredDataStorage.GetDataStorage(StormModType.Base);

        StormXmlElement effectDefault = XmlReaderHelper.GetStormXmlElement("""<CEffect default="1"><Chance value="0.5" /><Marker value="Damage" /></CEffect>""");
        StormXmlElement effectDamageDefault = XmlReaderHelper.GetStormXmlElement("""<CEffectDamage default="1"><Chance value="1" /><Kind value="Basic" /></CEffectDamage>""");

        dataStorage.AddBaseClassCatalogName(effectDefault, "Effect");
        dataStorage.AddBaseClassCatalogName(effectDamageDefault, "Effect");
        dataStorage.AddElementWithNoId(effectDefault);
        dataStorage.AddElementWithNoId(effectDamageDefault);

        return layeredDataStorage;
    }
}
