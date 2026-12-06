namespace Heroes.StormData.Xml.Parsing.Tests;

[TestClass]
public sealed class StormXmlFileParserTests
{
    [TestMethod]
    public void Parse_GeneralElements_ReturnsItems()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <const id="$XalatathLife" value="1330"/>
            <SMarker>
              <Link value="Abil/##id##"/>
              <MatchFlags index="Link" value="1"/>
              <MismatchFlags index="Id" value="1"/>
            </SMarker>
            <SCost>
              <Charge Link="Abil/##id##"/>
              <Cooldown Link="Abil/##id##"/>
            </SCost>
            <CAbil default="1">
              <Name value="Abil/Name/##id##"/>
              <TechPlayer value="Upkeep"/>
              <TargetMessage value="Abil/TargetMessage/DefaultTargetMessage"/>
              <OrderArray>
                <Color value="255,0,255,0"/>
                <Model value="Assets\UI\Feedback\WayPointConfirm\WayPointConfirm.m3"/>
                <LineTexture value="Assets\Textures\WayPointLine.dds"/>
              </OrderArray>
              <SharedFlags index="DisableWhileDead" value="1"/>
              <SharedFlags index="AllowQuickCastCustomization" value="1"/>
              <SharedFlags index="TargetCursorVisibleInBlackMask" value="1"/>
            </CAbil>
            <CButton id="JainaConeOfCold" parent="StormButtonParent">
              <Tooltip value="Button/Tooltip/JainaConeofCold" />
            </CButton>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        result.Should().HaveCount(5);
        result[0].ElementName.Should().Be("const");
        result[1].ElementName.Should().Be("Marker");
        result[2].ElementName.Should().Be("Cost");
        result[3].ElementName.Should().Be("Abil");
        result[3].IsDefault.Should().BeTrue();
        result[4].ElementName.Should().Be("Button");
        result[4].Id.Should().Be("JainaConeOfCold");
        result[4].Parent.Should().Be("StormButtonParent");
    }

    [TestMethod]
    public void Parse_ConstNoExpression_ShouldReturnConstElement()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <const id="$XalatathLife" value="1330" />
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlElement element = result[0];
        StormXmlConstElement constElement = (StormXmlConstElement)element;

        constElement.ElementName.Should().Be("const");
        constElement.ElementType.Should().Be(StormXmlElementType.Const);
        constElement.Id.Should().Be("$XalatathLife");
        constElement.EvaluateAsExpression.Should().BeFalse();
        constElement.Value.Should().Be("1330");
        constElement.GetValueAsInt32().Should().Be(1330);
    }

    [TestMethod]
    public void Parse_ConstWithExpression_ShouldKeepValueAsWritten()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();
        DataStorage dataStorage = layeredDataStorage.GetDataStorage(StormModType.Base);

        dataStorage.AddConstElement(XmlReaderHelper.GetStormXmlConstElement(
            """
            <const id="$XalatathDarkHeartRitualLinkDamage" value="35" />
            """));

        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser(layeredDataStorage);

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <const id="$XalatathDarkHeartRitualSecondaryLinkDamage" value="/($XalatathDarkHeartRitualLinkDamage 2)" evaluateAsExpression="1" />
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlElement element = result[0];
        StormXmlConstElement constElement = (StormXmlConstElement)element;

        constElement.ElementName.Should().Be("const");
        constElement.ElementType.Should().Be(StormXmlElementType.Const);
        constElement.Id.Should().Be("$XalatathDarkHeartRitualSecondaryLinkDamage");
        constElement.EvaluateAsExpression.Should().BeTrue();
        constElement.Value.Should().Be("/($XalatathDarkHeartRitualLinkDamage 2)");
    }

    [TestMethod]
    public void Parse_AttributeValueIsAConstWithExpression_ShouldReturnEvaluatedValue()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();
        DataStorage dataStorage = layeredDataStorage.GetDataStorage(StormModType.Base);

        dataStorage.AddConstElement(XmlReaderHelper.GetStormXmlConstElement(
            """
            <const id="$XalatathDarkHeartRitualLinkDamage" value="35" />
            """));

        StormXmlConstElement constElement = XmlReaderHelper.GetStormXmlConstElement(
            """
            <const id="$XalatathDarkHeartRitualSecondaryLinkDamage" value="/($XalatathDarkHeartRitualLinkDamage 2)" evaluateAsExpression="1" />
            """);

        dataStorage.AddConstElement(constElement);

        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser(layeredDataStorage);

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CEffectDamage id="XalatathDarkHeartRitualSecondaryLinkDamage">
              <Amount value="$XalatathDarkHeartRitualSecondaryLinkDamage" />
            </CEffectDamage>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        result[0].Members["Amount"].Value.RawValue.Should().Be("17.5");

        // the evaluated value is not stored in the const
        constElement.Value.Should().Be("/($XalatathDarkHeartRitualLinkDamage 2)");
    }

    [TestMethod]
    [DataRow("1.1", "33", "0.0332")] // XalatathVoidEruptionV2ExplosionDamageTokenScale, 0.033333 is not a fixed-point step
    [DataRow("0.3", "100", "0.003")] // DiabloBlackSoulstoneMaxHealthPercentageGainPerToken
    [DataRow("1488", "48", "31")] // LucioSoundBarrierShieldPerStack
    [DataRow("200", "6", "33.3333")] // XalatathMarkedResilienceShieldHealthPerStack
    public void Parse_AttributeValueIsAConstWithExpression_ShouldReturnFixedPointValue(string dividend, string divisor, string expected)
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();
        DataStorage dataStorage = layeredDataStorage.GetDataStorage(StormModType.Base);

        dataStorage.AddConstElement(XmlReaderHelper.GetStormXmlConstElement(
            $"""
            <const id="$Dividend" value="{dividend}" />
            """));

        dataStorage.AddConstElement(XmlReaderHelper.GetStormXmlConstElement(
            $"""
            <const id="$Divisor" value="{divisor}" />
            """));

        dataStorage.AddConstElement(XmlReaderHelper.GetStormXmlConstElement(
            """
            <const id="$Result" value="/($Dividend $Divisor)" evaluateAsExpression="1" />
            """));

        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser(layeredDataStorage);

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CBehaviorBuff id="Result">
              <Modification value="$Result" />
            </CBehaviorBuff>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        result[0].Members["Modification"].Value.RawValue.Should().Be(expected);
    }

    [TestMethod]
    public void Parse_AttributeValueIsAConstWithNegateExpression_ShouldRoundDownToFixedPointValue()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();
        DataStorage dataStorage = layeredDataStorage.GetDataStorage(StormModType.Base);

        dataStorage.AddConstElement(XmlReaderHelper.GetStormXmlConstElement(
            """
            <const id="$TyraelElDruinsMightSlowAmountPos" value="0.3" />
            """));

        dataStorage.AddConstElement(XmlReaderHelper.GetStormXmlConstElement(
            """
            <const id="$TyraelElDruinsMightSlowAmount" value="negate($TyraelElDruinsMightSlowAmountPos)" evaluateAsExpression="1" />
            """));

        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser(layeredDataStorage);

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CBehaviorBuff id="TyraelElDruinsMightSlow">
              <UnifiedMoveSpeedFactor value="$TyraelElDruinsMightSlowAmount" />
            </CBehaviorBuff>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        result[0].Members["UnifiedMoveSpeedFactor"].Value.RawValue.Should().Be("-0.3");
    }

    [TestMethod]
    public void Parse_ConstWithoutExpression_ShouldKeepExactValue()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser(layeredDataStorage);

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <const id="$DiabloBlackSoulstoneMaxHealthPercentageGain" value="0.3" />
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlConstElement constElement = (StormXmlConstElement)result[0];

        constElement.Value.Should().Be("0.3");
    }

    [TestMethod]
    [DataRow("5", "-5")]
    [DataRow("-10", "10")]
    [DataRow("0.0001", "-0.0001")] // kept exact, not rounded down to a fixed-point step
    [DataRow("0", "0")]
    public void Parse_AttributeValueIsANegatedConstant_ShouldReturnNegatedExactValue(string constValue, string expected)
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        layeredDataStorage.GetDataStorage(StormModType.Base).AddConstElement(XmlReaderHelper.GetStormXmlConstElement(
            $"""
            <const id="$ThrallEchooftheElementsStackLossOnDeath" value="{constValue}" />
            """));

        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser(layeredDataStorage);

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CEffectModifyTokenCount id="ThrallEchooftheElementsDeathReduceProgress">
              <Value value="-$ThrallEchooftheElementsStackLossOnDeath" />
            </CEffectModifyTokenCount>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        result[0].Members["Value"].Value.RawValue.Should().Be(expected);
    }

    [TestMethod]
    public void Parse_AttributeValueIsANegatedConstantNotFound_ShouldReturnZero()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser(layeredDataStorage);

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CUnit id="ArthasArmyOfTheDeadGhoul">
              <LifeRegenRate value="-$DoesNotExist" />
            </CUnit>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        result[0].Members["LifeRegenRate"].Value.RawValue.Should().Be("0");
    }

    [TestMethod]
    public void Parse_AttributeValueIsAConstWithNegatedConstantInExpression_ShouldReturnEvaluatedValue()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();
        DataStorage dataStorage = layeredDataStorage.GetDataStorage(StormModType.Base);

        dataStorage.AddConstElement(XmlReaderHelper.GetStormXmlConstElement(
            """
            <const id="$ArthasArmyOfTheDeadGhoulDecayRate" value="60" />
            """));

        dataStorage.AddConstElement(XmlReaderHelper.GetStormXmlConstElement(
            """
            <const id="$ArthasArmyOfTheDeadGhoulLifeDuration" value="/(1200 -$ArthasArmyOfTheDeadGhoulDecayRate)" evaluateAsExpression="1" />
            """));

        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser(layeredDataStorage);

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CBehaviorBuff id="ArthasArmyOfTheDeadGhoulTimedLife">
              <Duration value="$ArthasArmyOfTheDeadGhoulLifeDuration" />
            </CBehaviorBuff>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        result[0].Members["Duration"].Value.RawValue.Should().Be("-20");
    }

    [TestMethod]
    public void Parse_ConstsReferToEachOther_ShouldNotThrow()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();
        DataStorage dataStorage = layeredDataStorage.GetDataStorage(StormModType.Base);

        dataStorage.AddConstElement(XmlReaderHelper.GetStormXmlConstElement(
            """
            <const id="$First" value="+($Second 1)" evaluateAsExpression="1" />
            """));

        dataStorage.AddConstElement(XmlReaderHelper.GetStormXmlConstElement(
            """
            <const id="$Second" value="+($First 1)" evaluateAsExpression="1" />
            """));

        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser(layeredDataStorage);

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CUnit id="Loop">
              <LifeMax value="$First" />
            </CUnit>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        result[0].Members["LifeMax"].Value.TryGetDouble(out _).Should().BeTrue();
    }

    [TestMethod]
    public void Parse_HasIdAttribute_ShouldReturnId()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CEffectDamage id="StormBoltDamage"></CEffectDamage>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlElement element = result[0];
        element.ElementName.Should().Be("EffectDamage");
        element.ElementType.Should().Be(StormXmlElementType.Class);
        element.Id.Should().Be("StormBoltDamage");
    }

    [TestMethod]
    public void Parse_HasNoIdAttribute_ShouldReturnNull()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CEffectDamage></CEffectDamage>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlElement element = result[0];
        element.Id.Should().BeNull();
    }

    [TestMethod]
    public void Parse_HasParentAttribute_ShouldReturnParent()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CEffectDamage parent="StormSpell"></CEffectDamage>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlElement element = result[0];
        element.Parent.Should().Be("StormSpell");
    }

    [TestMethod]
    public void Parse_HasNoParentAttribute_ShouldReturnNull()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CEffectDamage></CEffectDamage>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlElement element = result[0];
        element.Parent.Should().BeNull();
    }

    [TestMethod]
    public void Parse_HasDefaultAttribute_ShouldReturnTrue()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CAbil default="1"></CAbil>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlElement element = result[0];
        element.IsDefault.Should().BeTrue();
    }

    [TestMethod]
    public void Parse_HasDefaultAttribute_ShouldReturnFalse()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CAbil default="0"></CAbil>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlElement element = result[0];
        element.IsDefault.Should().BeFalse();
    }

    [TestMethod]
    public void Parse_HasNoDefaultAttribute_ShouldReturnFalse()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CAbil></CAbil>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlElement element = result[0];
        element.IsDefault.Should().BeFalse();
    }

    [TestMethod]
    public void Parse_HasOrderArrayProperty_ShouldReturnLineTexture()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CAbil>
              <OrderArray index="0" LineTexture="Assets\Textures\Storm_WayPointLine.dds" />
            </CAbil>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlElement element = result[0];
        element.ElementName.Should().Be("Abil");
        element.Members["OrderArray"].ByIndex["0"]["LineTexture"].Value.ToString().Should().Be(@"Assets\Textures\Storm_WayPointLine.dds");
    }

    [TestMethod]
    public void Parse_HasNumericalIndexes_ShouldReturnLineTexture()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CAbil>
              <OrderArray index="0" LineTexture="Assets\Textures\Storm_WayPointLine_0.dds" />
              <OrderArray LineTexture="Assets\Textures\Storm_WayPointLine_1.dds" />
              <OrderArray index="2" LineTexture="Assets\Textures\Storm_WayPointLine_2.dds" />
            </CAbil>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlElement element = result[0];
        element.ElementName.Should().Be("Abil");
        element.Members["OrderArray"].ByIndex[0]["LineTexture"].Value.ToString().Should().Be(@"Assets\Textures\Storm_WayPointLine_0.dds");
        element.Members["OrderArray"].ByIndex[1]["LineTexture"].Value.ToString().Should().Be(@"Assets\Textures\Storm_WayPointLine_1.dds");
        element.Members["OrderArray"].ByIndex[2]["LineTexture"].Value.ToString().Should().Be(@"Assets\Textures\Storm_WayPointLine_2.dds");
    }

    [TestMethod]
    public void Parse_HasNamedArrayIndex_ShouldReturnValues()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CAbil default="1">
              <SharedFlags index="DisableWhileDead" value="1" />
              <SharedFlags index="AllowQuickCastCustomization" value="1" />
            </CAbil>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlElement element = result[0];
        element.ElementName.Should().Be("Abil");
        element.IsDefault.Should().BeTrue();

        element.Members["SharedFlags"].ByIndex["DisableWhileDead"].Value.ToString().Should().Be("1");
        element.Members["SharedFlags"].ByIndex["AllowQuickCastCustomization"].Value.ToString().Should().Be("1");
    }

    [TestMethod]
    public void Parse_HasNumericalIndexInnerArray_ShouldReturnValues()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CHero id="KelThuzad">
              <HeroAbilArray Abil="KelThuzadDeathAndDecay" Button="KelThuzadDeathAndDecay">
                <Flags index="0" value="1" />
                <Flags value="2" />
                <Flags value="3" />
                </HeroAbilArray>
              <HeroAbilArray Abil="KelThuzadFrostNova" Button="KelThuzadFrostNova">
                <Flags index="0" value="1" />
                <Flags value="2" />
                <Flags value="3" />
              </HeroAbilArray>
              <HeroAbilArray Abil="KelThuzadChains" Button="KelThuzadChains">
                <Flags index="0" value="1" />
                <Flags value="2" />
                <Flags value="3" />
              </HeroAbilArray>
            </CHero>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlElement element = result[0];
        element.ElementName.Should().Be("Hero");
        element.Id.Should().Be("KelThuzad");
        element.IsDefault.Should().BeFalse();

        element.Members["HeroAbilArray"].ByIndex["0"]["Abil"].Value.ToString().Should().Be("KelThuzadDeathAndDecay");
        element.Members["HeroAbilArray"].ByIndex["0"]["Flags"].ByIndex["0"].Value.ToString().Should().Be("1");

        element.Members["HeroAbilArray"].ByIndex["2"]["Abil"].Value.ToString().Should().Be("KelThuzadChains");
        element.Members["HeroAbilArray"].ByIndex["2"]["Flags"].ByIndex["2"].Value.ToString().Should().Be("3");
    }

    [TestMethod]
    public void Parse_HasElementWithInnerElement_ShouldReturnValues()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CBehaviorTokenCounter id="KelThuzadMasterOfTheColdDarkToken">
              <Max value="30" />
              <ConditionalEvents Compare="GE" CompareValue="15">
              <Event Effect="KelThuzadMasterOfTheColdDarkTier1ModifyPlayer" />
              </ConditionalEvents>
            </CBehaviorTokenCounter>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlElement element = result[0];
        element.ElementName.Should().Be("BehaviorTokenCounter");
        element.Id.Should().Be("KelThuzadMasterOfTheColdDarkToken");
        element.IsDefault.Should().BeFalse();

        element.Members["ConditionalEvents"].ByIndex["0"]["Compare"].Value.ToString().Should().Be("GE");
        element.Members["ConditionalEvents"].ByIndex["0"]["CompareValue"].Value.ToString().Should().Be("15");
        element.Members["ConditionalEvents"].ByIndex["0"]["Event"].ByMember["Effect"].Value.ToString().Should().Be("KelThuzadMasterOfTheColdDarkTier1ModifyPlayer");
    }

    [TestMethod]
    public void Parse_HasAbilityModificationArray_ShouldReturnValues()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CTalent id="AnubarakMasteryEpicenterBurrowCharge">
              <AbilityModificationArray Compare="GE" CompareValue="15">
                <Modifications>
                  <Field value="AreaArray[0].Radius" />
                  <Value value="1.600000" />
                </Modifications>
                <Modifications>
                  <Field value="Chance" />
                  <Value value="1.000000" />
                </Modifications>
                <Modifications>
                  <Field value="AnubarakBurrowChargeCursorSplat" />
                  <Value value="0.600000" />
                </Modifications>
              </AbilityModificationArray>
            </CTalent>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlElement element = result[0];
        element.Id.Should().Be("AnubarakMasteryEpicenterBurrowCharge");
        element.IsDefault.Should().BeFalse();

        element.Members["AbilityModificationArray"].ByIndex["0"]["Modifications"].ByIndex["0"]["Field"].Value.ToString().Should().Be("AreaArray[0].Radius");
        element.Members["AbilityModificationArray"].ByIndex["0"]["Modifications"].ByIndex["0"]["Value"].Value.ToString().Should().Be("1.600000");
        element.Members["AbilityModificationArray"].ByIndex["0"]["Modifications"].ByIndex["1"]["Field"].Value.ToString().Should().Be("Chance");
        element.Members["AbilityModificationArray"].ByIndex["0"]["Modifications"].ByIndex["1"]["Value"].Value.ToString().Should().Be("1.000000");
        element.Members["AbilityModificationArray"].ByIndex["0"]["Modifications"].ByIndex["2"]["Field"].Value.ToString().Should().Be("AnubarakBurrowChargeCursorSplat");
        element.Members["AbilityModificationArray"].ByIndex["0"]["Modifications"].ByIndex["2"]["Value"].Value.ToString().Should().Be("0.600000");
    }

    [TestMethod]
    public void Parse_CUserInstances_ShouldReturnValues()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CUser id="EndOfMatchGeneralAward">
              <Instances Id="Generic Instance"/>
              <Instances Id="Experienced">
                <Fixed Fixed="12335">
                  <Field Id="Base"/>
                </Fixed>
                <GameLink GameLink="EndOfMatchAwardMostXPContributionBoolean">
                  <Field Id="Score Value Boolean"/>
                </GameLink>
                <String String="01">
                  <Field Id="Award Badge Index"/>
                </String>
                <String String="true">
                  <Field Id="Present as Ratio"/>
                </String>
                <Text Text="UserData/EndOfMatchGeneralAward/Experienced_Award Name">
                  <Field Id="Award Name"/>
                </Text>
                <Text Text="UserData/EndOfMatchGeneralAward/Experienced_Description">
                  <Field Id="Description"/>
                </Text>
                <Text Text="UserData/EndOfMatchGeneralAward/Experienced_Tooltip Text">
                  <Field Id="Tooltip Text"/>
                </Text>
              </Instances>
              <Instances Id="Master of the Curse">
                <Fixed Fixed="1498">
                  <Field Id="Base"/>
                </Fixed>
                <GameLink GameLink="EndOfMatchAwardMostCurseDamageDoneBoolean">
                  <Field Id="Score Value Boolean"/>
                </GameLink>
                <String String="16">
                  <Field Id="Award Badge Index"/>
                </String>
                <String String="true">
                  <Field Id="Present as Ratio"/>
                </String>
                <Text Text="UserData/EndOfMatchMapSpecificAward/Master of the Curse_Award Name">
                  <Field Id="Award Name"/>
                </Text>
                <Text Text="UserData/EndOfMatchMapSpecificAward/Master of the Curse_Description">
                  <Field Id="Description"/>
                </Text>
                <Text Text="UserData/EndOfMatchMapSpecificAward/Master of the Curse_Tooltip Text">
                  <Field Id="Tooltip Text"/>
                </Text>
              </Instances>
            </CUser>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlElement element = result[0];
        element.ElementName.Should().Be("User");
        element.Id.Should().Be("EndOfMatchGeneralAward");

        StormXmlMember instance = element.Members["Instances"].ByIndex["1"];

        instance["String"].ByIndex["0"]["String"].Value.RawValue.Should().Be("01");
        instance["Text"].ByIndex["0"]["Text"].Value.RawValue.Should().Be("UserData/EndOfMatchGeneralAward/Experienced_Award Name");
        instance["Text"].ByIndex["0"]["Field"].ByMember["Id"].Value.RawValue.Should().Be("Award Name");
    }

    [TestMethod]
    public void Parse_CEmoticonImage_ShouldReturnValues()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CEmoticon id="greymane_rofl">
              <Image Index="5" Width="29" TextureSheet="storm_emoji_greymane_sheet" />
              <Expression value="Rofl"/>
            </CEmoticon>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlElement element = result[0];
        StormXmlArray image = element.Members["Image"];

        element.Members["Expression"].Value.RawValue.Should().Be("Rofl");
        image.IsArray.Should().BeFalse();
        image.ByMember["Index"].Value.RawValue.Should().Be("5");
        image.ByMember["Width"].Value.RawValue.Should().Be("29");
        image.ByMember["TextureSheet"].Value.RawValue.Should().Be("storm_emoji_greymane_sheet");
    }

    [TestMethod]
    [DataRow("Index")]
    [DataRow("index")]
    public void Parse_CTypeDescriptionRewardIcon_ShouldReturnIndexAsValue(string indexAttributeName)
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            $"""
            <CTypeDescription id="RewardPortrait">
              <RewardIcon {indexAttributeName}="3" TextureSheet="ui_heroes_portraits_sheet" />
            </CTypeDescription>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlArray rewardIcon = result[0].Members["RewardIcon"];

        rewardIcon.IsArray.Should().BeFalse();
        rewardIcon.ByMember[indexAttributeName].Value.RawValue.Should().Be("3");
        rewardIcon.ByMember["TextureSheet"].Value.RawValue.Should().Be("ui_heroes_portraits_sheet");
    }

    [TestMethod]
    public void Parse_ImageWithIndexOutsideCEmoticon_ShouldReturnArray()
    {
        // arrange - only Image elements in CEmoticon elements have an index attribute that is a value
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CActorModel id="TestActor">
              <Image index="1" Width="29" />
            </CActorModel>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlArray image = result[0].Members["Image"];

        image.IsArray.Should().BeTrue();
        image.ByIndex[1]["Width"].Value.RawValue.Should().Be("29");
    }

    [TestMethod]
    [DataRow("GroupIcon")]
    [DataRow("Wireframe")]
    public void Parse_GroupIconOrWireframeImageWithNoIndex_ShouldReturnEachAsAnArrayItem(string parentElementName)
    {
        // arrange - Image is an array in GroupIcon and Wireframe, an image for each team
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            $"""
            <CActorUnit id="TownGateL2Parent" parent="TownBaseStructure">
              <{parentElementName}>
                <Image value="Assets\Textures\Storm_UI_InGame_TargetInfoPanel_Unit_BoE_Building_Gate_Heaven.dds" />
                <Image value="Assets\Textures\Storm_UI_InGame_TargetInfoPanel_Unit_BoE_Building_Gate_Hell.dds" />
              </{parentElementName}>
            </CActorUnit>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlArray image = result[0].Members[parentElementName].ByMember["Image"];

        image.IsArray.Should().BeTrue();
        image.GetIndexes().Should().Equal("0", "1");
        image.ByIndex[0].Value.RawValue.Should().Be(@"Assets\Textures\Storm_UI_InGame_TargetInfoPanel_Unit_BoE_Building_Gate_Heaven.dds");
        image.ByIndex[1].Value.RawValue.Should().Be(@"Assets\Textures\Storm_UI_InGame_TargetInfoPanel_Unit_BoE_Building_Gate_Hell.dds");
    }

    [TestMethod]
    public void Parse_FootprintLayersRowsWithNoIndex_ShouldReturnEachAsAnArrayItem()
    {
        // arrange - Rows is an array in Layers, a row of the footprint for each one
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CFootprint id="Footprint3x3Contour">
              <Layers index="Place" Area="-1,-1,2,2">
                <Rows value=".x." />
                <Rows value="xxx" />
                <Rows value=".x." />
              </Layers>
            </CFootprint>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlArray rows = result[0].Members["Layers"].ByIndex["Place"]["Rows"];

        rows.IsArray.Should().BeTrue();
        rows.GetIndexes().Should().Equal("0", "1", "2");
        rows.ByIndex[0].Value.RawValue.Should().Be(".x.");
        rows.ByIndex[1].Value.RawValue.Should().Be("xxx");
        rows.ByIndex[2].Value.RawValue.Should().Be(".x.");
    }

    [TestMethod]
    public void Parse_FootprintLayersSetsWithNoIndex_ShouldReturnEachAsAnArrayItem()
    {
        // arrange - Sets is an array in Layers, a set for each character used in its Rows
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CFootprint id="Footprint8x6CreepSourceBuild">
              <Layers index="Check" Area="-1,-1,2,2">
                <Sets Character="x">
                  <Negative index="NoBuild" value="1" />
                </Sets>
                <Sets Character="c">
                  <Negative index="NoCreep" value="1" />
                </Sets>
                <Rows value="xcx" />
              </Layers>
            </CFootprint>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlArray sets = result[0].Members["Layers"].ByIndex["Check"]["Sets"];

        sets.IsArray.Should().BeTrue();
        sets.GetIndexes().Should().Equal("0", "1");
        sets.ByIndex[0]["Character"].Value.RawValue.Should().Be("x");
        sets.ByIndex[0]["Negative"].ByIndex["NoBuild"].Value.RawValue.Should().Be("1");
        sets.ByIndex[1]["Character"].Value.RawValue.Should().Be("c");
        sets.ByIndex[1]["Negative"].ByIndex["NoCreep"].Value.RawValue.Should().Be("1");
    }

    [TestMethod]
    public void MergeChild_FootprintLayersSetsWithNoIndex_IsAddedAfterTheParentSets()
    {
        // arrange - the child's Sets of the same layer is a set of its own, the default's x set is kept
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CFootprint default="1" id="TestFootprintDefault">
              <Layers index="Check" Area="-1,-1,1,1">
                <Sets Character="x">
                  <Negative index="NoBuild" value="1" />
                </Sets>
              </Layers>
            </CFootprint>
            <CFootprint id="Footprint8x6CreepSourceBuild" parent="TestFootprintDefault">
              <Layers index="Check" Area="-1,-1,2,2">
                <Sets Character="c">
                  <Negative index="NoCreep" value="1" />
                </Sets>
              </Layers>
            </CFootprint>
            """);

        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        StormXmlElement element = result[0];

        // act
        element.MergeChild(result[1]);

        // assert
        StormXmlArray sets = element.Members["Layers"].ByIndex["Check"]["Sets"];

        sets.IsArray.Should().BeTrue();
        sets.GetIndexes().Should().Equal("0", "1");
        sets.ByIndex[0]["Character"].Value.RawValue.Should().Be("x");
        sets.ByIndex[1]["Character"].Value.RawValue.Should().Be("c");
        sets.ByIndex[1].ContainsMember("Negative").Should().BeTrue();
        sets.ByIndex[1]["Negative"].ContainsIndex("NoBuild").Should().BeFalse();
    }

    [TestMethod]
    [DataRow("Groups")]
    [DataRow("Lines")]
    public void Parse_ConversationTagsWithNoIndex_ShouldReturnEachAsAnArrayItem(string parentElementName)
    {
        // arrange - Tags is an array in the Groups and Lines of a conversation
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            $"""
            <CConversation id="PayloadVO">
              <{parentElementName}>
                <Id value="Line00001" />
                <Tags value="Left" />
                <Tags value="Observer" />
              </{parentElementName}>
            </CConversation>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlArray tags = result[0].Members[parentElementName].ByIndex[0]["Tags"];

        tags.IsArray.Should().BeTrue();
        tags.GetIndexes().Should().Equal("0", "1");
        tags.ByIndex[0].Value.RawValue.Should().Be("Left");
        tags.ByIndex[1].Value.RawValue.Should().Be("Observer");
    }

    [TestMethod]
    public void Parse_RowsAndTagsOutsideTheirArrayParents_ShouldReturnSingleElement()
    {
        // arrange - Rows is a single value in CTextureSheet elements and Tags is a single element in CAchievement elements
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CTextureSheet id="TestSheet">
              <Rows value="4" />
            </CTextureSheet>
            <CAchievement id="TestAchievement">
              <Tags Value="CSTM" Check="Absent" />
            </CAchievement>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlArray rows = result[0].Members["Rows"];
        StormXmlArray tags = result[1].Members["Tags"];

        rows.IsArray.Should().BeFalse();
        rows.Value.RawValue.Should().Be("4");
        tags.IsArray.Should().BeFalse();
        tags.ByMember["Value"].Value.RawValue.Should().Be("CSTM");
        tags.ByMember["Check"].Value.RawValue.Should().Be("Absent");
    }

    [TestMethod]
    public void Parse_CEffectModifyUnitWeaponWithNoIndex_ShouldReturnEachAsAnArrayItemWithItsWeaponValue()
    {
        // arrange - Weapon is an array in CEffectModifyUnit elements, the Weapon element inside each item is its value
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CEffectModifyUnit id="ArtanisModifyWeaponCooldown">
              <Weapon Weapon="HeroArtanis" CooldownOperation="Set" />
              <Weapon>
                <Weapon value="HeroArtanisTwinBlades" />
                <CooldownOperation value="Set" />
              </Weapon>
            </CEffectModifyUnit>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlArray weapon = result[0].Members["Weapon"];

        weapon.IsArray.Should().BeTrue();
        weapon.GetIndexes().Should().Equal("0", "1");
        weapon.ByIndex[0]["Weapon"].Value.RawValue.Should().Be("HeroArtanis");
        weapon.ByIndex[1]["Weapon"].IsArray.Should().BeFalse();
        weapon.ByIndex[1]["Weapon"].Value.RawValue.Should().Be("HeroArtanisTwinBlades");
        weapon.ByIndex[1]["CooldownOperation"].Value.RawValue.Should().Be("Set");
    }

    [TestMethod]
    public void Parse_CUserInstanceValuesWithNoIndex_ShouldReturnEachAsAnArrayItem()
    {
        // arrange - an instance has a value for each field, so its Int, GameLink and Unit values are arrays in CUser elements
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CUser id="TestWaves">
              <Instances Id="Wave">
                <Int Int="1">
                  <Field Id="Count" Index="2" />
                </Int>
                <Int Int="2">
                  <Field Id="Count" Index="1" />
                </Int>
                <GameLink GameLink="ZergRoach">
                  <Field Id="Attacking Units" Index="2" />
                </GameLink>
                <GameLink GameLink="ZergHydralisk">
                  <Field Id="Attacking Units" Index="1" />
                </GameLink>
                <Unit Unit="ZergZergling">
                  <Field Id="Wave 1" />
                </Unit>
              </Instances>
            </CUser>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlMember instance = result[0].Members["Instances"].ByIndex[0];

        instance["Int"].IsArray.Should().BeTrue();
        instance["Int"].ByIndex[0]["Int"].Value.RawValue.Should().Be("1");
        instance["Int"].ByIndex[1]["Int"].Value.RawValue.Should().Be("2");
        instance["GameLink"].IsArray.Should().BeTrue();
        instance["GameLink"].ByIndex[0]["GameLink"].Value.RawValue.Should().Be("ZergRoach");
        instance["GameLink"].ByIndex[1]["GameLink"].Value.RawValue.Should().Be("ZergHydralisk");
        instance["Unit"].IsArray.Should().BeTrue();
        instance["Unit"].ByIndex[0]["Unit"].Value.RawValue.Should().Be("ZergZergling");
    }

    [TestMethod]
    public void Parse_UnitOutsideCUser_ShouldReturnSingleElement()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CHero id="Abathur">
              <Unit value="HeroAbathur" />
            </CHero>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlArray unit = result[0].Members["Unit"];

        unit.IsArray.Should().BeFalse();
        unit.Value.RawValue.Should().Be("HeroAbathur");
    }

    [TestMethod]
    public void Parse_LookAtStartAndStopWithNoIndex_ShouldReturnEachAsAnArrayItem()
    {
        // arrange - Start and Stop are arrays in the Types of a look at actor
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CActorLookAt id="TestLookAt">
              <Types>
                <Start Group="Head" Weight="0.75" Time="250" />
                <Start Group="Chest" Weight="0.5" Time="375" />
                <Stop Group="Head" Weight="1" Time="250" />
                <Stop Group="Chest" Weight="1" Time="750" />
              </Types>
            </CActorLookAt>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlArray types = result[0].Members["Types"];

        types.ByMember["Start"].IsArray.Should().BeTrue();
        types.ByMember["Start"].ByIndex[0]["Group"].Value.RawValue.Should().Be("Head");
        types.ByMember["Start"].ByIndex[1]["Group"].Value.RawValue.Should().Be("Chest");
        types.ByMember["Stop"].IsArray.Should().BeTrue();
        types.ByMember["Stop"].ByIndex[1]["Time"].Value.RawValue.Should().Be("750");
    }

    [TestMethod]
    public void Parse_StartAndOffsetsOutsideTheirArrayParents_ShouldReturnSingleElement()
    {
        // arrange - Start is a single value in CBehaviorCreepSource elements and Offsets is a single value in a CFootprint Shape
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CBehaviorCreepSource id="ZagaraCreepTumorCreepSource">
              <Start value="Footprint1x1ZagaraCreepSourceStart" />
            </CBehaviorCreepSource>
            <CFootprint id="Footprint5x5Contour">
              <Shape>
                <Offsets value="-1.5,-2.5;1.5,-2.5" />
              </Shape>
            </CFootprint>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlArray start = result[0].Members["Start"];
        StormXmlArray offsets = result[1].Members["Shape"].ByMember["Offsets"];

        start.IsArray.Should().BeFalse();
        start.Value.RawValue.Should().Be("Footprint1x1ZagaraCreepSourceStart");
        offsets.IsArray.Should().BeFalse();
        offsets.Value.RawValue.Should().Be("-1.5,-2.5;1.5,-2.5");
    }

    [TestMethod]
    public void Parse_PathingProbeOffsetsWithNoIndex_ShouldReturnEachAsAnArrayItem()
    {
        // arrange - Offsets is an array in CBehaviorPathingTypeProbes elements
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CBehaviorPathingTypeProbes id="TestProbes">
              <Offsets OffsetAngle="-50" RelativeFacing="Velocity" OffsetByRadius="1">
                <OffsetVector Y="-0.3125" />
              </Offsets>
              <Offsets RelativeFacing="Velocity" OffsetByRadius="1">
                <OffsetVector Y="-0.3125" />
              </Offsets>
            </CBehaviorPathingTypeProbes>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlArray offsets = result[0].Members["Offsets"];

        offsets.IsArray.Should().BeTrue();
        offsets.GetIndexes().Should().Equal("0", "1");
        offsets.ByIndex[0]["OffsetAngle"].Value.RawValue.Should().Be("-50");
        offsets.ByIndex[1].ContainsMember("OffsetAngle").Should().BeFalse();
        offsets.ByIndex[1]["OffsetVector"].ByMember["Y"].Value.RawValue.Should().Be("-0.3125");
    }

    [TestMethod]
    public void Parse_ImageWithNoIndexOutsideGroupIconOrWireframe_ShouldReturnSingleElement()
    {
        // arrange - Image is only an array in GroupIcon and Wireframe elements
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CActorUnit id="TestActor">
              <Image value="first.dds" />
              <Image value="second.dds" />
              <Portrait>
                <Image value="portrait.dds" />
              </Portrait>
            </CActorUnit>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlArray image = result[0].Members["Image"];
        StormXmlArray portraitImage = result[0].Members["Portrait"].ByMember["Image"];

        image.IsArray.Should().BeFalse();
        image.Value.RawValue.Should().Be("second.dds");
        portraitImage.IsArray.Should().BeFalse();
        portraitImage.Value.RawValue.Should().Be("portrait.dds");
    }

    [TestMethod]
    public void Parse_ArrayIndexDoesNotStartAtZero_ShouldReturnValuesAtTheirIndexes()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CUnit id="HeroAbathur">
              <CardLayouts index="0">
                <LayoutButtons index="1" Face="Attack" Type="AbilCmd" AbilCmd="attack,Execute" Slot="Attack" />
                <LayoutButtons index="2" Face="AcquireMove" Type="AbilCmd" AbilCmd="move,AcquireMove" Slot="Attack" />
                <LayoutButtons Face="AbathurSymbiote" Type="AbilCmd" AbilCmd="AbathurSymbiote,Execute" Slot="Ability1" />
                <LayoutButtons Face="AbathurToxicNest" Type="AbilCmd" AbilCmd="AbathurToxicNest,Execute" Slot="Ability2" />
                <LayoutButtons Face="AbathurDeepTunnel" Type="AbilCmd" AbilCmd="AbathurDeepTunnel,Execute" Slot="Mount" />
              </CardLayouts>
            </CUnit>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlArray layoutButtons = result[0].Members["CardLayouts"].ByIndex["0"]["LayoutButtons"];

        // index 0 is not in the XML, so it is an empty placeholder
        layoutButtons.GetIndexes().Should().Equal("0", "1", "2", "3", "4", "5");
        layoutButtons.ByIndex[0].Count.Should().Be(0);
        layoutButtons.ByIndex[1]["Face"].Value.GetString().Should().Be("Attack");
        layoutButtons.ByIndex[2]["Face"].Value.GetString().Should().Be("AcquireMove");
        layoutButtons.ByIndex[3]["Face"].Value.GetString().Should().Be("AbathurSymbiote");
        layoutButtons.ByIndex[4]["Face"].Value.GetString().Should().Be("AbathurToxicNest");
        layoutButtons.ByIndex[5]["Face"].Value.GetString().Should().Be("AbathurDeepTunnel");
    }

    [TestMethod]
    public void Parse_HasMultipleTooltipAppenders_ShouldReturnTooltipAppendersAsArrayItems()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CButton id="SamuroAdvancingStrikes" parent="StormButtonParent">
              <TooltipAppender Validator="SamuroHasDeflectionTalent" Face="SamuroDeflectionTalent" />
              <TooltipAppender Validator="SamuroHasPressTheAttack" Face="SamuroPressTheAttack" />
              <TooltipAppender Validator="SamuroHasBlademastersPursuit" Face="SamuroBlademastersPursuitTalent" />
              <Icon value="Assets\Textures\storm_ui_icon_samuro_flowingstrikes.dds" />
              <HotkeyAlias value="SamuroMirrorImage" />
              <TooltipCooldownOverrideText value="SamuroImageTransmission" />
            </CButton>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlArray tooltipAppender = result[0].Members["TooltipAppender"];

        tooltipAppender.IsArray.Should().BeTrue();
        tooltipAppender.GetIndexes().Should().Equal("0", "1", "2");

        tooltipAppender.ByIndex[0]["Face"].Value.GetString().Should().Be("SamuroDeflectionTalent");
        tooltipAppender.ByIndex[1]["Face"].Value.GetString().Should().Be("SamuroPressTheAttack");
        tooltipAppender.ByIndex[2]["Face"].Value.GetString().Should().Be("SamuroBlademastersPursuitTalent");

        tooltipAppender.ByIndex[0]["Validator"].Value.GetString().Should().Be("SamuroHasDeflectionTalent");
        tooltipAppender.ByIndex[1]["Validator"].Value.GetString().Should().Be("SamuroHasPressTheAttack");
        tooltipAppender.ByIndex[2]["Validator"].Value.GetString().Should().Be("SamuroHasBlademastersPursuit");
    }

    [TestMethod]
    public void Parse_RepeatedListElementWithNoIndex_ShouldReturnEachAsAnArrayItem()
    {
        // arrange - AtMaxEvents is a list, so each one is an event of its own rather than merged over the one before it
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CBehaviorTokenCounter id="CrusaderPunishSubdueTalentTokenCounter" parent="StormGenericToken">
              <AtMaxEvents EventId="QuestComplete" Effect="CrusaderPunishApplySubdueTalentCompletionCarry" />
              <AtMaxEvents Effect="TalentQuestCompletionDummyModifyUnit" />
              <AtMaxEvents Effect="CrusaderPunishApplySubdueTalentDummyToken" />
            </CBehaviorTokenCounter>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlArray atMaxEvents = result[0].Members["AtMaxEvents"];

        atMaxEvents.IsArray.Should().BeTrue();
        atMaxEvents.GetIndexes().Should().Equal("0", "1", "2");
        atMaxEvents.ByIndex[0]["EventId"].Value.RawValue.Should().Be("QuestComplete");
        atMaxEvents.ByIndex[0]["Effect"].Value.RawValue.Should().Be("CrusaderPunishApplySubdueTalentCompletionCarry");
        atMaxEvents.ByIndex[1].ContainsMember("EventId").Should().BeFalse();
        atMaxEvents.ByIndex[1]["Effect"].Value.RawValue.Should().Be("TalentQuestCompletionDummyModifyUnit");
        atMaxEvents.ByIndex[2].ContainsMember("EventId").Should().BeFalse();
        atMaxEvents.ByIndex[2]["Effect"].Value.RawValue.Should().Be("CrusaderPunishApplySubdueTalentDummyToken");
    }

    [TestMethod]
    [DataRow("CBehaviorTokenCounter", "IncreaseEvents")]
    [DataRow("CBehaviorTokenCounter", "DecreaseEvents")]
    [DataRow("CBehaviorTokenCounter", "AtMinEvents")]
    [DataRow("CActorUnit", "EventDataFootprint")]
    [DataRow("CGameUI", "AltSoundtrack")]
    public void Parse_ListElementWrittenOnceOrMoreWithNoIndex_ShouldReturnEachAsAnArrayItem(string rootElementName, string elementName)
    {
        // arrange - these are lists in the game (written elsewhere with a numeric index or removed), so each one is an item of its own
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            $"""
            <{rootElementName} id="TestElement">
              <{elementName} EventId="First" />
              <{elementName} Effect="Second" />
            </{rootElementName}>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlArray items = result[0].Members[elementName];

        items.IsArray.Should().BeTrue();
        items.GetIndexes().Should().Equal("0", "1");
        items.ByIndex[0]["EventId"].Value.RawValue.Should().Be("First");
        items.ByIndex[0].ContainsMember("Effect").Should().BeFalse();
        items.ByIndex[1]["Effect"].Value.RawValue.Should().Be("Second");
        items.ByIndex[1].ContainsMember("EventId").Should().BeFalse();
    }

    [TestMethod]
    public void MergeChild_TokenCounterIncreaseEventsWithNoIndex_IsAddedAfterTheParentEvent()
    {
        // arrange - the child's event is an event of its own, not merged into the parent's QuestIncrease event
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CBehaviorTokenCounter default="1" id="StormQuestToken">
              <IncreaseEvents EventId="QuestIncrease" />
            </CBehaviorTokenCounter>
            <CBehaviorTokenCounter id="AlarakSadismToken" parent="StormQuestToken">
              <IncreaseEvents Effect="AlarakSadismTokenModifiedDummy" />
            </CBehaviorTokenCounter>
            """);

        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        StormXmlElement element = result[0];

        // act
        element.MergeChild(result[1]);

        // assert
        StormXmlArray increaseEvents = element.Members["IncreaseEvents"];

        increaseEvents.IsArray.Should().BeTrue();
        increaseEvents.GetIndexes().Should().Equal("0", "1");
        increaseEvents.ByIndex[0]["EventId"].Value.RawValue.Should().Be("QuestIncrease");
        increaseEvents.ByIndex[0].ContainsMember("Effect").Should().BeFalse();
        increaseEvents.ByIndex[1]["Effect"].Value.RawValue.Should().Be("AlarakSadismTokenModifiedDummy");
        increaseEvents.ByIndex[1].ContainsMember("EventId").Should().BeFalse();
    }

    [TestMethod]
    public void MergeChild_ListElementWithNoIndex_IsAddedAfterTheParentItems()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CActorUnit default="1" id="StormHeroBase">
              <Aliases value="AnimOverrideReceiverStand" />
              <Aliases value="_Hero" />
            </CActorUnit>
            <CActorUnit id="HeroAlarak" parent="StormHeroBase">
              <Aliases value="_UsesAdditionalMacGuffin" />
            </CActorUnit>
            """);

        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        StormXmlElement element = result[0];

        // act
        element.MergeChild(result[1]);

        // assert
        StormXmlArray aliases = element.Members["Aliases"];

        aliases.IsArray.Should().BeTrue();
        aliases.GetIndexes().Should().Equal("0", "1", "2");
        aliases.ByIndex[0].Value.RawValue.Should().Be("AnimOverrideReceiverStand");
        aliases.ByIndex[1].Value.RawValue.Should().Be("_Hero");
        aliases.ByIndex[2].Value.RawValue.Should().Be("_UsesAdditionalMacGuffin");
    }

    [TestMethod]
    public void MergeChild_ListElementWithNoIndexInParentAndIndexInChild_ChildChangesTheParentItem()
    {
        // arrange - the parent's AtMaxEvents has no index, so it is item 0, which the child's index 0 changes
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CBehaviorTokenCounter default="1" id="StormQuestToken">
              <AtMaxEvents EventId="QuestComplete" />
            </CBehaviorTokenCounter>
            <CBehaviorTokenCounter id="ZuljinHeadhunterQuestToken" parent="StormQuestToken">
              <AtMaxEvents index="0" Effect="ZuljinHeadhunterQuestCompleteSet" />
              <AtMaxEvents index="1" Effect="ZuljinHeadhunterQuestCompleteDummy" />
            </CBehaviorTokenCounter>
            """);

        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        StormXmlElement element = result[0];

        // act
        element.MergeChild(result[1]);

        // assert
        StormXmlArray atMaxEvents = element.Members["AtMaxEvents"];

        atMaxEvents.IsArray.Should().BeTrue();
        atMaxEvents.GetIndexes().Should().Equal("0", "1");
        atMaxEvents.ByIndex[0]["EventId"].Value.RawValue.Should().Be("QuestComplete");
        atMaxEvents.ByIndex[0]["Effect"].Value.RawValue.Should().Be("ZuljinHeadhunterQuestCompleteSet");
        atMaxEvents.ByIndex[1]["Effect"].Value.RawValue.Should().Be("ZuljinHeadhunterQuestCompleteDummy");
    }

    [TestMethod]
    public void Parse_HasProcessingInstructions_ShouldReturnValues()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CVoiceLine default="1" id="StormVoiceLineCommonBase">
              <?token id="heroid" type="CHeroLink" value="Bogus"?>
              <Hero value="##heroid##" />
              <TileTexture value="Assets\Textures\Storm_UI_Voice_##heroid##.dds" />
            </CVoiceLine>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlElement element = result[0];
        element.Id.Should().Be("StormVoiceLineCommonBase");
        element.IsDefault.Should().BeTrue();

        element.Members["heroid"].Value.GetString().Should().Be("Bogus");
    }

    [TestMethod]
    public void Parse_RepeatedNonArrayElement_MergesOverEarlierElement()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CAbilEffectTarget id="TestAbil">
              <?token id="amount" type="CFixed" value="2"?>
              <Cost>
                <Charge Link="TestCharge" />
                <Amount value="1" />
              </Cost>
              <Cost>
                <Amount value="##amount##" />
              </Cost>
            </CAbilEffectTarget>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlArray cost = result[0].Members["Cost"];

        cost.IsArray.Should().BeFalse();
        cost.ByMember["Charge"].ByMember["Link"].Value.RawValue.Should().Be("TestCharge");
        cost.ByMember["Amount"].Value.RawValue.Should().Be("##amount##");
        cost.ByMember["Amount"].Value.GetString().Should().Be("2");
    }

    [TestMethod]
    public void MergeChild_RemoveAttributeInArray_ArrayElementsAreRemoved()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CUnit default="1" id="StormHeroMountedCustom" parent="StormHero">
              <CardLayouts>
                <!--total index 22-->
                <LayoutButtons Face="LockedHeroicAbility" Type="Passive" Requirements="UltimateNotUnlocked" Slot="Heroic" />
                <LayoutButtons Face="Hearthstone" Type="AbilCmd" AbilCmd="Hearthstone,Execute" Slot="Hearth" />
                <LayoutButtons Face="Attack" Type="AbilCmd" AbilCmd="attack,Execute" Slot="Attack" />
                <LayoutButtons Face="AcquireMove" Type="AbilCmd" AbilCmd="move,AcquireMove" Slot="Attack" />
                <LayoutButtons Face="Stop" Type="AbilCmd" AbilCmd="HoldFire,Stop" Slot="Stop" />
                <LayoutButtons Face="MoveHoldPosition" Type="AbilCmd" AbilCmd="HoldFire,HoldFire" Slot="Hold" />
                <LayoutButtons Face="Cancel" Type="CancelTargetMode" Slot="Cancel" />
                <LayoutButtons Face="MoonwellDrink" Type="AbilCmd" AbilCmd="FountainDrink,Execute" Slot="Interact" />
                <LayoutButtons Face="MoonwellDrink" Type="AbilCmd" AbilCmd="FountainDrinkOnCooldown,Execute" Slot="Interact" />
                <LayoutButtons Face="CaptureMacGuffin" Type="AbilCmd" AbilCmd="CaptureMacGuffin,Execute" Slot="Interact" />
                <LayoutButtons Face="SmartCommandUnitInteraction" Type="AbilCmd" AbilCmd="SmartCommandUnitInteraction,Execute" Slot="Interact" />
                <LayoutButtons Face="MountCabooseSmartCommandUnitInteraction" Type="AbilCmd" AbilCmd="MountCabooseSmartCommandUnitInteraction,Execute" Slot="Interact" />
                <LayoutButtons Face="Move" Type="AbilCmd" AbilCmd="move,Move" Slot="Cancel" />
                <LayoutButtons Face="Tease" Type="AbilCmd" AbilCmd="stop,Tease" Slot="Taunt" />
                <LayoutButtons Face="Dance" Type="AbilCmd" AbilCmd="stop,Dance" Slot="Dance" />
                <LayoutButtons Face="MapMechanicAbilityInstant" Type="AbilCmd" AbilCmd="MapMechanicAbilityInstant,Execute" Slot="MapMechanic" />
                <LayoutButtons Face="MapMechanicAbility" Type="AbilCmd" AbilCmd="MapMechanicAbilityTarget,Execute" Slot="MapMechanic" />
                <LayoutButtons Face="MapMechanicAbility2" Type="AbilCmd" AbilCmd="MapMechanicAbilityTarget2,Execute" Slot="MapMechanic" />
                <LayoutButtons Face="LockedMapMechanicAbility" Type="Passive" Slot="MapMechanic" />
                <LayoutButtons Face="MapMechanicAbilityParent" Type="AbilCmd" AbilCmd="MapMechanicAbilityParent,Execute" Slot="MapMechanic" />
                <LayoutButtons Face="LootSpray" Type="AbilCmd" AbilCmd="LootSpray,Execute" Slot="Spray" />
                <LayoutButtons Face="LootYellVoiceLine" Type="AbilCmd" AbilCmd="LootYellVoiceLine,Execute" Slot="Voice" />
                <LayoutButtons Face="Move" Type="AbilCmd" AbilCmd="move,Move" Slot="ForceMove" />
              </CardLayouts>
            </CUnit>
            <CUnit id="HeroGall" parent="StormHeroMountedCustom">
              <CardLayouts index="0">
                <LayoutButtons index="1" Face="Dance" Type="AbilCmd" AbilCmd="stop,Dance" Slot="Dance" />
                <LayoutButtons index="2" Face="LootSpray" Type="AbilCmd" AbilCmd="LootSpray,Execute" Slot="Spray" />
                <LayoutButtons index="3" Face="LootYellVoiceLine" Type="AbilCmd" AbilCmd="LootYellVoiceLine,Execute" Slot="Voice" />
                <LayoutButtons index="4" Face="GallTwistingNetherActivated" Type="AbilCmd" AbilCmd="GallTwistingNetherActivated,Execute" Slot="Heroic" />
                <LayoutButtons index="5" Face="GallTwistingNether" Type="AbilCmd" AbilCmd="GallShiftingNether,Execute" Slot="Heroic" />
                <LayoutButtons index="6" Face="GallTwistingNether" Type="AbilCmd" AbilCmd="GallTwistingNether,Execute" Slot="Heroic" />
                <LayoutButtons index="7" Face="GallShadowboltVolley" Type="AbilCmd" AbilCmd="GallShadowBoltVolleyMoltenBlockDummy,Execute" Slot="Heroic" />
                <LayoutButtons index="8" Face="GallShadowflame" Type="AbilCmd" AbilCmd="GallShadowflame,Execute" Slot="Ability1" />
                <LayoutButtons index="9" Face="GallDoubleBackAbility" Type="AbilCmd" AbilCmd="GallDoubleBack,Execute" Slot="Ability2" />
                <LayoutButtons index="10" Face="GallDreadOrb" Type="AbilCmd" AbilCmd="GallDreadOrb,Execute" Slot="Ability2" />
                <LayoutButtons index="11" Face="GallRunicBlast" Type="AbilCmd" AbilCmd="GallRunicBlast,Execute" Slot="Ability3" />
                <LayoutButtons index="12" Face="GallShoveHotbar" Type="AbilCmd" AbilCmd="GallShove,Execute" Slot="Mount" />
                <LayoutButtons index="13" Face="GallOgreRageActivated" Type="AbilCmd" AbilCmd="GallOgreRage,Execute" Slot="Trait" />
                <LayoutButtons index="14" Face="GallOgreRagePassive" Type="Passive" AbilCmd="" Slot="Trait" />
                <LayoutButtons index="15" Face="GallShadowboltVolley" Type="AbilCmd" AbilCmd="GallShadowboltVolley,Execute" Slot="Heroic" />
                <LayoutButtons index="16" removed="1" />
                <LayoutButtons index="17" removed="1" />
                <LayoutButtons index="18" removed="1" />
                <LayoutButtons index="19" removed="1" />
                <LayoutButtons index="20" removed="1" />
                <LayoutButtons index="21" removed="1" />
                <LayoutButtons index="22" removed="1" />
              </CardLayouts>
            </CUnit>
            """);

        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        StormXmlElement element = result[0];

        // act
        element.MergeChild(result[1]);

        // assert
        StormXmlArray layoutButtons = element.Members["CardLayouts"].ByIndex["0"]["LayoutButtons"];

        layoutButtons.GetIndexes().Should().HaveCount(16);

        // index 0 is untouched from the parent
        layoutButtons.ByIndex[0]["Face"].Value.RawValue.Should().Be("LockedHeroicAbility");
        layoutButtons.ByIndex[0]["Type"].Value.RawValue.Should().Be("Passive");
        layoutButtons.ByIndex[0]["Requirements"].Value.RawValue.Should().Be("UltimateNotUnlocked");
        layoutButtons.ByIndex[0]["Slot"].Value.RawValue.Should().Be("Heroic");

        // indexes 1-15 are overridden by the merging element
        layoutButtons.ByIndex[1]["Face"].Value.RawValue.Should().Be("Dance");
        layoutButtons.ByIndex[1]["AbilCmd"].Value.RawValue.Should().Be("stop,Dance");
        layoutButtons.ByIndex[1]["Slot"].Value.RawValue.Should().Be("Dance");
        layoutButtons.ByIndex[4]["Face"].Value.RawValue.Should().Be("GallTwistingNetherActivated");
        layoutButtons.ByIndex[4]["AbilCmd"].Value.RawValue.Should().Be("GallTwistingNetherActivated,Execute");
        layoutButtons.ByIndex[4]["Slot"].Value.RawValue.Should().Be("Heroic");
        layoutButtons.ByIndex[8]["Face"].Value.RawValue.Should().Be("GallShadowflame");
        layoutButtons.ByIndex[8]["AbilCmd"].Value.RawValue.Should().Be("GallShadowflame,Execute");
        layoutButtons.ByIndex[8]["Slot"].Value.RawValue.Should().Be("Ability1");
        layoutButtons.ByIndex[14]["Face"].Value.RawValue.Should().Be("GallOgreRagePassive");
        layoutButtons.ByIndex[14]["Type"].Value.RawValue.Should().Be("Passive");
        layoutButtons.ByIndex[14]["AbilCmd"].Value.RawValue.Should().BeEmpty();
        layoutButtons.ByIndex[14]["Slot"].Value.RawValue.Should().Be("Trait");
        layoutButtons.ByIndex[15]["Face"].Value.RawValue.Should().Be("GallShadowboltVolley");
        layoutButtons.ByIndex[15]["Type"].Value.RawValue.Should().Be("AbilCmd");
        layoutButtons.ByIndex[15]["AbilCmd"].Value.RawValue.Should().Be("GallShadowboltVolley,Execute");
        layoutButtons.ByIndex[15]["Slot"].Value.RawValue.Should().Be("Heroic");

        // indexes 16-22 are removed
        for (int i = 0; i <= 15; i++)
            layoutButtons.ContainsIndex(i).Should().BeTrue($"index {i} should still exist");

        for (int i = 16; i <= 22; i++)
            layoutButtons.ContainsIndex(i).Should().BeFalse($"index {i} should have been removed");
    }

    [TestMethod]
    public void MergeChild_RemoveAttributeInArrayMiddleIndex_LaterArrayElementsKeepTheirIndexes()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CUnit default="1" id="StormHeroParent">
              <LayoutButtons Face="Hearthstone" Slot="Hearth" />
              <LayoutButtons Face="Attack" Slot="Attack" />
              <LayoutButtons Face="Stop" Slot="Stop" />
              <LayoutButtons Face="Dance" Slot="Dance" />
              <LayoutButtons Face="LootSpray" Slot="Spray" />
            </CUnit>
            <CUnit id="HeroChild" parent="StormHeroParent">
              <LayoutButtons index="2" removed="1" />
              <LayoutButtons index="3" Face="Tease" />
            </CUnit>
            """);

        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        StormXmlElement element = result[0];

        // act
        element.MergeChild(result[1]);

        // assert
        StormXmlArray layoutButtons = element.Members["LayoutButtons"];

        layoutButtons.GetIndexes().Should().Equal("0", "1", "3", "4");
        layoutButtons.ContainsIndex(2).Should().BeFalse();
        layoutButtons.ContainsIndex("2").Should().BeFalse();
        layoutButtons.TryGetByIndex(2, out _).Should().BeFalse();
        layoutButtons.ByIndex[1]["Face"].Value.RawValue.Should().Be("Attack");
        layoutButtons.ByIndex[3]["Face"].Value.RawValue.Should().Be("Tease");
        layoutButtons.ByIndex[3]["Slot"].Value.RawValue.Should().Be("Dance");
        layoutButtons.ByIndex[4]["Face"].Value.RawValue.Should().Be("LootSpray");
    }

    [TestMethod]
    public void MergeChild_RemoveAttributeInArrayNamedIndex_ArrayElementIsRemoved()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CAbil default="1">
              <SharedFlags index="DisableWhileDead" value="1" />
              <SharedFlags index="AllowQuickCastCustomization" value="1" />
              <SharedFlags index="TargetCursorVisibleInBlackMask" value="1" />
            </CAbil>
            <CAbil id="TestAbil">
              <SharedFlags index="AllowQuickCastCustomization" removed="1" />
            </CAbil>
            """);

        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        StormXmlElement element = result[0];

        // act
        element.MergeChild(result[1]);

        // assert
        StormXmlArray sharedFlags = element.Members["SharedFlags"];

        sharedFlags.GetIndexes().Should().Equal("DisableWhileDead", "TargetCursorVisibleInBlackMask");
        sharedFlags.ContainsIndex("AllowQuickCastCustomization").Should().BeFalse();
        sharedFlags.ByIndex["TargetCursorVisibleInBlackMask"].Value.RawValue.Should().Be("1");
    }

    [TestMethod]
    public void Parse_ValueAttributeIsAssetReference_ShouldReturnAssetTextValue()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddAssetText(layeredDataStorage, StormModType.Base, "UI_Portrait_Alarak", @"Assets\Textures\ui_targetportrait_hero_alarak.dds");

        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser(layeredDataStorage);

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CHero id="Alarak">
              <Portrait value="@UI_Portrait_Alarak" />
            </CHero>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        result[0].Members["Portrait"].Value.RawValue.Should().Be(@"Assets\Textures\ui_targetportrait_hero_alarak.dds");
    }

    [TestMethod]
    public void Parse_NonValueAttributeIsAssetReference_ShouldReturnAssetTextValue()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddAssetText(layeredDataStorage, StormModType.Base, "UI_WayPointLine", @"Assets\Textures\Storm_WayPointLine.dds");

        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser(layeredDataStorage);

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CAbil>
              <OrderArray index="0" LineTexture="@UI_WayPointLine" />
            </CAbil>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        result[0].Members["OrderArray"].ByIndex["0"]["LineTexture"].Value.RawValue.Should().Be(@"Assets\Textures\Storm_WayPointLine.dds");
    }

    [TestMethod]
    public void Parse_RootElementAttributeIsAssetReference_ShouldReturnAssetTextValue()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddAssetText(layeredDataStorage, StormModType.Base, "UI_Model_Alarak", @"Assets\Units\Heroes\Alarak\Alarak.m3");

        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser(layeredDataStorage);

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CModel id="Alarak" Model="@UI_Model_Alarak" />
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        result[0].Id.Should().Be("Alarak");
        result[0].Members["Model"].Value.RawValue.Should().Be(@"Assets\Units\Heroes\Alarak\Alarak.m3");
    }

    [TestMethod]
    public void Parse_AssetReferenceNotFound_ShouldReturnEmptyValue()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CHero id="Alarak">
              <Portrait value="@UI_Portrait_Alarak" />
            </CHero>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlValue value = result[0].Members["Portrait"].Value;
        value.HasValue.Should().BeTrue();
        value.RawValue.Should().BeEmpty();
    }

    [TestMethod]
    public void Parse_AssetReferenceWithDifferentCasing_ShouldReturnEmptyValue()
    {
        // arrange - asset ids are case-sensitive
        LayeredDataStorage layeredDataStorage = new();

        AddAssetText(layeredDataStorage, StormModType.Base, "UI_Portrait_Alarak", @"Assets\Textures\ui_targetportrait_hero_alarak.dds");

        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser(layeredDataStorage);

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CHero id="Alarak">
              <Portrait value="@ui_portrait_alarak" />
            </CHero>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        result[0].Members["Portrait"].Value.RawValue.Should().BeEmpty();
    }

    [TestMethod]
    public void Parse_AssetReferenceIsOnlyAtSign_ShouldReturnEmptyValue()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddAssetText(layeredDataStorage, StormModType.Base, "UI_Portrait_Alarak", @"Assets\Textures\ui_targetportrait_hero_alarak.dds");

        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser(layeredDataStorage);

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CHero id="Alarak">
              <Portrait value="@" />
            </CHero>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        result[0].Members["Portrait"].Value.RawValue.Should().BeEmpty();
    }

    [TestMethod]
    public void Parse_AssetReferenceAssetTextValueIsEmpty_ShouldReturnEmptyValue()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddAssetText(layeredDataStorage, StormModType.Base, "UI_Portrait_Alarak", string.Empty);

        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser(layeredDataStorage);

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CHero id="Alarak">
              <Portrait value="@UI_Portrait_Alarak" />
            </CHero>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        result[0].Members["Portrait"].Value.RawValue.Should().BeEmpty();
    }

    [TestMethod]
    public void Parse_AssetReferenceInMultipleLayers_ShouldReturnCustomAssetTextValue()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddAssetText(layeredDataStorage, StormModType.Base, "UI_Portrait_Alarak", "base.dds");
        AddAssetText(layeredDataStorage, StormModType.Map, "UI_Portrait_Alarak", "map.dds");
        AddAssetText(layeredDataStorage, StormModType.Custom, "UI_Portrait_Alarak", "custom.dds");

        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser(layeredDataStorage);

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CHero id="Alarak">
              <Portrait value="@UI_Portrait_Alarak" />
            </CHero>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        result[0].Members["Portrait"].Value.RawValue.Should().Be("custom.dds");
    }

    [TestMethod]
    public void Parse_AssetTextValueContainsConstant_ShouldNotEvaluateConstant()
    {
        // arrange - the asset text value is used as is, it is not evaluated as a $ constant
        LayeredDataStorage layeredDataStorage = new();

        layeredDataStorage.GetDataStorage(StormModType.Base).AddConstElement(XmlReaderHelper.GetStormXmlConstElement(
            """
            <const id="$AlarakLife" value="1330" />
            """));
        AddAssetText(layeredDataStorage, StormModType.Base, "AlarakLifeAsset", "$AlarakLife");

        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser(layeredDataStorage);

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CUnit id="HeroAlarak">
              <LifeMax value="@AlarakLifeAsset" />
            </CUnit>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        result[0].Members["LifeMax"].Value.RawValue.Should().Be("$AlarakLife");
    }

    [TestMethod]
    public void Parse_AssetReferenceContainsConstant_ShouldLookUpAssetNotConstant()
    {
        // arrange - a value starting with '@' is always an asset reference, even if it contains a '$'
        LayeredDataStorage layeredDataStorage = new();

        layeredDataStorage.GetDataStorage(StormModType.Base).AddConstElement(XmlReaderHelper.GetStormXmlConstElement(
            """
            <const id="$AlarakLife" value="1330" />
            """));

        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser(layeredDataStorage);

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CUnit id="HeroAlarak">
              <LifeMax value="@$AlarakLife" />
            </CUnit>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        result[0].Members["LifeMax"].Value.RawValue.Should().BeEmpty();
    }

    [TestMethod]
    [DataRow("Alarak@Portrait")]
    [DataRow(" @UI_Portrait_Alarak")]
    [DataRow("UI_Portrait_Alarak@")]
    public void Parse_AtSignNotAtStartOfValue_ShouldReturnValueAsIs(string attributeValue)
    {
        // arrange - only a leading '@' makes it an asset reference
        LayeredDataStorage layeredDataStorage = new();

        AddAssetText(layeredDataStorage, StormModType.Base, "UI_Portrait_Alarak", @"Assets\Textures\ui_targetportrait_hero_alarak.dds");

        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser(layeredDataStorage);

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            $"""
            <CHero id="Alarak">
              <Portrait value="{attributeValue}" />
            </CHero>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        result[0].Members["Portrait"].Value.RawValue.Should().Be(attributeValue);
    }

    [TestMethod]
    public void Parse_ConstElementValueIsAssetReference_ShouldReturnAssetTextValue()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddAssetText(layeredDataStorage, StormModType.Base, "UI_Portrait_Alarak", @"Assets\Textures\ui_targetportrait_hero_alarak.dds");

        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser(layeredDataStorage);

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <const id="$AlarakPortrait" value="@UI_Portrait_Alarak" />
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlConstElement constElement = (StormXmlConstElement)result[0];
        constElement.Id.Should().Be("$AlarakPortrait");
        constElement.Value.Should().Be(@"Assets\Textures\ui_targetportrait_hero_alarak.dds");
    }

    [TestMethod]
    public void Parse_IdAttributeStartsWithAtSign_ShouldReturnIdAsIs()
    {
        // arrange - the id attribute is never an asset reference
        LayeredDataStorage layeredDataStorage = new();

        AddAssetText(layeredDataStorage, StormModType.Base, "Alarak", @"Assets\Textures\ui_targetportrait_hero_alarak.dds");

        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser(layeredDataStorage);

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <CHero id="@Alarak">
              <Portrait value="@Alarak" />
            </CHero>
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.Parse(reader, StormFileHelper.CreateStormFile())];

        // assert
        result[0].Id.Should().Be("@Alarak");
        result[0].Members["Portrait"].Value.RawValue.Should().Be(@"Assets\Textures\ui_targetportrait_hero_alarak.dds");
    }

    // adds the asset text directly to the text cache of the given layer
    [TestMethod]
    public void ParseStyleFile_ConstantAndStyleElements_ReturnsOnlyConstantAndStyleElements()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <Constant name="ColorGray" val="a7a7a7" />
            <Include path="UI/Other.stormstyle" />
            <Style name="ReticleEnemy" template="Storm_Tutorial_Reticle_Text" textcolor="#ColorGray" />
            <Style name="NoTemplate" fontflags="Shadow" />
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.ParseStyleFile(reader, StormFileHelper.CreateStormFile())];

        // assert
        result.Should().HaveCount(3);

        StormXmlStyleConstantElement constantElement = (StormXmlStyleConstantElement)result[0];
        constantElement.ElementName.Should().Be("Constant");
        constantElement.ElementType.Should().Be(StormXmlElementType.StyleConstant);
        constantElement.Name.Should().Be("ColorGray");
        constantElement.Id.Should().Be("ColorGray");
        constantElement.HasId.Should().BeTrue();
        constantElement.Value.Should().Be("a7a7a7");

        StormXmlStyleElement styleElement = (StormXmlStyleElement)result[1];
        styleElement.ElementName.Should().Be("Style");
        styleElement.ElementType.Should().Be(StormXmlElementType.Style);
        styleElement.Name.Should().Be("ReticleEnemy");
        styleElement.Id.Should().Be("ReticleEnemy");
        styleElement.HasTemplate.Should().BeTrue();
        styleElement.Template.Should().Be("Storm_Tutorial_Reticle_Text");
        styleElement.Members["textcolor"].Value.RawValue.Should().Be("#ColorGray");

        StormXmlStyleElement noTemplateElement = (StormXmlStyleElement)result[2];
        noTemplateElement.Name.Should().Be("NoTemplate");
        noTemplateElement.HasTemplate.Should().BeFalse();
        noTemplateElement.Template.Should().BeNull();
        noTemplateElement.Members["fontflags"].Value.RawValue.Should().Be("Shadow");
    }

    [TestMethod]
    public void ParseStyleFile_ValuesWithAtAndDollarSigns_ShouldNotBeResolved()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();
        AddAssetText(layeredDataStorage, StormModType.Base, "SomeAsset", "resolved");

        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser(layeredDataStorage);

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <Style name="Test" font="@SomeAsset" other="$Something" />
            """);

        // act
        List<StormXmlElement> result = [.. stormXmlFileParser.ParseStyleFile(reader, StormFileHelper.CreateStormFile())];

        // assert
        StormXmlStyleElement styleElement = (StormXmlStyleElement)result[0];
        styleElement.Members["font"].Value.RawValue.Should().Be("@SomeAsset");
        styleElement.Members["other"].Value.RawValue.Should().Be("$Something");
    }

    [TestMethod]
    public void ParseStyleFile_ConstantHasNoName_ThrowsException()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <Constant val="a7a7a7" />
            """);

        // act
        Action act = () => _ = stormXmlFileParser.ParseStyleFile(reader, StormFileHelper.CreateStormFile()).ToList();

        // assert
        act.Should().Throw<HeroesStormDataException>();
    }

    [TestMethod]
    public void Clone_StyleElements_ReturnsSameTypeAndValues()
    {
        // arrange
        StormXmlFileParser stormXmlFileParser = XmlReaderHelper.CreateStormXmlFileParser();

        using XmlReader reader = XmlReaderHelper.CreateXmlReader(
            """
            <Constant name="ColorGray" val="a7a7a7" />
            <Style name="ReticleEnemy" template="Storm_Tutorial_Reticle_Text" />
            """);

        List<StormXmlElement> result = [.. stormXmlFileParser.ParseStyleFile(reader, StormFileHelper.CreateStormFile())];

        // act
        StormXmlElement constantClone = result[0].Clone();
        StormXmlElement styleClone = result[1].Clone();

        // assert
        constantClone.Should().BeOfType<StormXmlStyleConstantElement>().Which.Value.Should().Be("a7a7a7");
        constantClone.ElementType.Should().Be(StormXmlElementType.StyleConstant);
        styleClone.Should().BeOfType<StormXmlStyleElement>().Which.Template.Should().Be("Storm_Tutorial_Reticle_Text");
        styleClone.ElementType.Should().Be(StormXmlElementType.Style);
    }

    private static void AddAssetText(LayeredDataStorage layeredDataStorage, StormModType stormModType, string id, string value)
    {
        layeredDataStorage.GetDataStorage(stormModType).TextCache.AssetTextsById.Dictionary.Add(id, new StringValue(value, StormFileHelper.CreateStormFile()));
    }
}
