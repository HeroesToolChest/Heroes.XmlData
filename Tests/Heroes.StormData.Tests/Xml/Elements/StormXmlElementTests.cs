namespace Heroes.StormData.Xml.Elements.Tests;

[TestClass]
public sealed class StormXmlElementTests
{
    [TestMethod]
    public void Id_HasId_ReturnsValue()
    {
        // arrange
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement(
            """
            <CAbil id="TestId" default="1" />
            """);

        // act
        string? result = element.Id;

        // assert
        result.Should().Be("TestId");
    }

    [TestMethod]
    public void Id_NoId_ReturnsValue()
    {
        // arrange
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement(
            """
            <CAbil default="1" />
            """);

        // act
        string? result = element.Id;

        // assert
        result.Should().BeNull();
    }

    [TestMethod]
    public void HasId_HasId_ReturnsTrue()
    {
        // arrange
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement(
            """
            <CAbil id="TestId" default="1" />
            """);

        // act
        bool result = element.HasId;

        // assert
        result.Should().BeTrue();
    }

    [TestMethod]
    public void HasId_NoId_ReturnsFalse()
    {
        // arrange
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement(
            """
            <CAbil default="1" />
            """);

        // act
        bool result = element.HasId;

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public void Parent_NoParent_ReturnsValue()
    {
        // arrange
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement(
            """
            <CAbil default="1" />
            """);

        // act
        string? result = element.Parent;

        // assert
        result.Should().BeNull();
    }

    [TestMethod]
    public void HasParent_NoParent_ReturnsFalse()
    {
        // arrange
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement(
            """
            <CAbil default="1" />
            """);

        // act
        bool result = element.HasParent;

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public void HasParent_HasParent_ReturnsTrue()
    {
        // arrange
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement(
            """
            <CAbil id="TestId" parent="TestParent" default="1" />
            """);

        // act
        bool result = element.HasParent;

        // assert
        result.Should().BeTrue();
    }

    [TestMethod]
    public void Parent_HasParent_ReturnsValue()
    {
        // arrange
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement(
            """
            <CAbil id="TestId" parent="TestParent" default="1" />
            """);

        // act
        string? result = element.Parent;

        // assert
        result.Should().Be("TestParent");
    }

    [TestMethod]
    public void IsDefault_HasDefault1_ReturnsTrue()
    {
        // arrange
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement(
            """
            <CAbil id="TestId" parent="TestParent" default="1" />
            """);

        // act
        bool result = element.IsDefault;

        // assert
        result.Should().BeTrue();
    }

    [TestMethod]
    public void IsDefault_HasDefault0_ReturnsFalse()
    {
        // arrange
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement(
            """
            <CAbil id="TestId" parent="TestParent" default="0" />
            """);

        // act
        bool result = element.IsDefault;

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public void IsDefault_HasNoDefault_ReturnsFalse()
    {
        // arrange
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement(
            """
            <CAbil id="TestId" parent="TestParent" />

            """);

        // act
        bool result = element.IsDefault;

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public void ElementType_ValidType_ReturnsType()
    {
        // arrange
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement(
            """
            <CAbil id="TestId" parent="TestParent" />

            """);

        // act
        StormXmlElementType result = element.ElementType;

        // assert
        result.Should().Be(StormXmlElementType.Class);
    }

    [TestMethod]
    public void ElementName_ValidValue_ReturnsCorrectString()
    {
        // arrange
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement(
            """
            <CAbil default="1" />
            """);

        // act
        string result = element.ElementName;

        // assert
        result.Should().Be("Abil");
    }

    [TestMethod]
    public void ElementNameWithDeclaration_ValidValue_ReturnsCorrectString()
    {
        // arrange
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement(
            """
            <CAbil default="1" />
            """);

        // act
        string result = element.ElementNameWithDeclaration;

        // assert
        result.Should().Be("CAbil");
    }

    [TestMethod]
    public void StormFiles_ValidValue_ReturnsCorrectList()
    {
        // arrange
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement(
            """
            <CAbil default="1" />
            """);

        // act
        IReadOnlyList<StormFile> result = element.StormFiles;

        // assert
        result.Should().ContainSingle();
    }

    [TestMethod]
    public void Members_AttributeAndElementSame_SameMemberAccess()
    {
        // arrange
        StormXmlElement element1 = XmlReaderHelper.GetStormXmlElement(
            """
            <CAbil default="1">
              <OrderArray>
                <LineTexture value="Assets\Textures\WayPointLine.dds" />
              </OrderArray>
            </CAbil>
            """);

        StormXmlElement element2 = XmlReaderHelper.GetStormXmlElement(
            """
            <CAbil default="1">
              <OrderArray index="0" LineTexture="Assets\Textures\WayPointLine.dds" />
            </CAbil>
            """);

        // act
        StormXmlMember result1 = element1.Members;
        StormXmlMember result2 = element2.Members;

        // assert
        result1["OrderArray"].ByIndex[0]["LineTexture"].Value.RawValue.Should().Be("Assets\\Textures\\WayPointLine.dds");
        result2["OrderArray"].ByIndex[0]["LineTexture"].Value.RawValue.Should().Be("Assets\\Textures\\WayPointLine.dds");
    }

    [TestMethod]
    public void Members_NonArrayValueAttributeAndElementSame_SameMemberAccess()
    {
        // arrange
        StormXmlElement element1 = XmlReaderHelper.GetStormXmlElement(
            """
            <CEffectDamage default="1">
              <LaunchLocation Value="SourceUnit" />
            </CEffectDamage>
            """);

        StormXmlElement element2 = XmlReaderHelper.GetStormXmlElement(
            """
            <CEffectDamage default="1">
              <LaunchLocation>
                <Value value="SourceUnit" />
              </LaunchLocation>
            </CEffectDamage>
            """);

        // act
        StormXmlMember result1 = element1.Members;
        StormXmlMember result2 = element2.Members;

        // assert
        result1["LaunchLocation"].ByMember["Value"].Value.RawValue.Should().Be("SourceUnit");
        result2["LaunchLocation"].ByMember["Value"].Value.RawValue.Should().Be("SourceUnit");
    }

    [TestMethod]
    public void Members_ArrayValueAttributeAndElementSame_SameMemberAccess()
    {
        // arrange
        StormXmlElement element1 = XmlReaderHelper.GetStormXmlElement(
            """
            <CEffectDamage default="1">
              <LeechScoreArray Value="SelfHealing" />
            </CEffectDamage>
            """);

        StormXmlElement element2 = XmlReaderHelper.GetStormXmlElement(
            """
            <CEffectDamage default="1">
              <LeechScoreArray>
                <Value value="SelfHealing" />
              </LeechScoreArray>
            </CEffectDamage>
            """);

        // act
        StormXmlMember result1 = element1.Members;
        StormXmlMember result2 = element2.Members;

        // assert
        result1["LeechScoreArray"].ByIndex[0]["Value"].Value.RawValue.Should().Be("SelfHealing");
        result2["LeechScoreArray"].ByIndex[0]["Value"].Value.RawValue.Should().Be("SelfHealing");
    }

    [TestMethod]
    public void Merge_SingleElement_MembersAreMerged()
    {
        // arrange
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement(
            """
            <CAbil default="1">
              <Name value="Abil/Name/##id##" />
              <TechPlayer value="Upkeep" />
              <TargetMessage value="Abil/TargetMessage/DefaultTargetMessage" />
              <OrderArray>
                <Color value="255,0,255,0" />
                <Model value="Assets\UI\Feedback\WayPointConfirm\WayPointConfirm.m3" />
                <LineTexture value="Assets\Textures\WayPointLine.dds" />
              </OrderArray>
              <SharedFlags index="DisableWhileDead" value="1" />
              <SharedFlags index="AllowQuickCastCustomization" value="1" />
              <SharedFlags index="TargetCursorVisibleInBlackMask" value="1" />
            </CAbil>
            """);

        StormXmlElement mergingElement = XmlReaderHelper.GetStormXmlElement(
            """
            <CAbilEffectInstant default="1">
              <CmdButtonArray index="Execute" AutoQueueId="Spell">
                <Flags index="Continuous" value="1" />
              </CmdButtonArray>
              <OrderArray index="0" LineTexture="Assets\Textures\Storm_WayPointLine.dds" />
              <Flags index="AllowMovement" value="1" />
              <Flags index="WaitToSpend" value="0" />
              <Flags index="ValidateButtonState" value="1" />
              <SharedFlags index="DisableWhileDead" value="0" />
            </CAbilEffectInstant>
            """);

        // act
        element.Merge(mergingElement);

        // assert
        element.ElementName.Should().Be("AbilEffectInstant");
        element.ElementType.Should().Be(StormXmlElementType.Class);
        element.Id.Should().BeNull();
        element.Parent.Should().BeNull();
        element.IsDefault.Should().BeTrue();
        element.Members["Name"].Value.RawValue.Should().Be("Abil/Name/##id##");
        element.Members["OrderArray"].ByIndex[0]["Color"].Value.RawValue.Should().Be("255,0,255,0");
        element.Members["OrderArray"].ByIndex[0]["Model"].Value.RawValue.Should().Be("Assets\\UI\\Feedback\\WayPointConfirm\\WayPointConfirm.m3");
        element.Members["OrderArray"].ByIndex[0]["LineTexture"].Value.RawValue.Should().Be("Assets\\Textures\\Storm_WayPointLine.dds");
        element.Members["SharedFlags"].ByIndex["DisableWhileDead"].Value.RawValue.Should().Be("0");
        element.Members["SharedFlags"].ByIndex["AllowQuickCastCustomization"].Value.RawValue.Should().Be("1");
        element.Members["SharedFlags"].ByIndex["TargetCursorVisibleInBlackMask"].Value.RawValue.Should().Be("1");
        element.Members["Flags"].ByIndex["AllowMovement"].Value.RawValue.Should().Be("1");
        element.Members["Flags"].ByIndex["WaitToSpend"].Value.RawValue.Should().Be("0");
        element.Members["Flags"].ByIndex["ValidateButtonState"].Value.RawValue.Should().Be("1");
        element.Members["CmdButtonArray"].ByIndex["Execute"]["AutoQueueId"].Value.RawValue.Should().Be("Spell");
        element.Members["CmdButtonArray"].ByIndex["Execute"]["Flags"].ByIndex["Continuous"].Value.RawValue.Should().Be("1");
    }

    [TestMethod]
    public void Merge_MultipleValuesWithIdThatHasParents_MembersAreMerged()
    {
        StormXmlElement baseElement = XmlReaderHelper.GetStormXmlElement(
            """
            <CEffect default="1">
              <Chance value="1" />
              <Marker Link="Effect/##id##" />
              <DamageModifierSource Value="Unknown" />
            </CEffect>
            """);

        StormXmlElement element2 = XmlReaderHelper.GetStormXmlElement(
            """
            <CEffectDamage default="1">
              <Visibility value="Snapshot" />
              <MaxCount value="4294967295" />
              <MinCountError value="CantFindEnoughTargets" />
              <LaunchLocation Value="SourceUnit" />
              <ImpactLocation Value="TargetUnitOrPoint" />
              <SearchFlags index="SameCliff" value="1" />
              <Kind value="Basic" />
              <KindSplash value="Basic" />
            </CEffectDamage>
            """);

        StormXmlElement element3 = XmlReaderHelper.GetStormXmlElement(
            """
            <CEffectDamage default="1" id="StormDamage">
              <ValidatorArray value="TargetNotInvulnerable" />
              <ResponseFlags index="Acquire" value="1" />
              <LeechScoreArray Value="SelfHealing" />
              <Visibility value="Visible" />
              <ImpactLocation History="Damage" />
              <AmountScoreArray Validator="IsHeroAndNotVehicleAndNotHallucination" Value="HeroDamage" />
              <AmountScoreArray Validator="IsStructureAndNotDestructible" Value="StructureDamage" />
              <AmountScoreArray Validator="IsStructureAndNotDestructible" Value="SiegeDamage" />
              <AmountScoreArray Validator="TargetMinion" Value="MinionDamage" />
              <AmountScoreArray Validator="TargetMinion" Value="SiegeDamage" />
              <AmountScoreArray Validator="TargetIsMercLaner" Value="SiegeDamage" />
              <AmountScoreArray Validator="TargetIsMercDefender" Value="CreepDamage" />
              <AmountScoreArray Validator="IsSummonedUnit" Value="SummonDamage" />
              <AmountScoreArray Validator="TargetIsSummonedandNotHeroic" Value="SiegeDamage" />
              <SplashHistory value="Damage" />
              <DamageModifierSource Value="Caster" />
              <LeechRecipientArray />
            </CEffectDamage>
            """);

        StormXmlElement element4 = XmlReaderHelper.GetStormXmlElement(
            """
            <CEffectDamage default="1" id="StormSpell" parent="StormDamage">
              <CritValidatorArray value="CritAliasSpellPower" />
              <Kind value="Ability" />
              <KindSplash value="Ability" />
            </CEffectDamage>
            """);

        StormXmlElement element5 = XmlReaderHelper.GetStormXmlElement(
            """
            <CEffectDamage id="StormBoltDamage" parent="StormSpell">
              <Amount value="110" />
              <CritValidatorArray index="0" value="CritAliasSpellPowerOrMuradinSledgehammerCombine" />
              <FlatModifierArray index="MuradinStormboltPerfectStorm" Accumulator="MuradinStormboltPerfectStormAccumulator" />
              <MultiplicativeModifierArray index="MuradinStormboltSledgehammer" Validator="HasMuradinStormhammerSledgehammerAndTargetNotHeroic" Modifier="2.5" />
            </CEffectDamage>
            """);

        // act - each element is the child of the one before it
        baseElement.MergeChild(element2);
        baseElement.MergeChild(element3);
        baseElement.MergeChild(element4);
        baseElement.MergeChild(element5);

        // assert
        baseElement.ElementName.Should().Be("EffectDamage");
        baseElement.Parent.Should().Be("StormSpell");
        baseElement.Members["ResponseFlags"].ByIndex["Acquire"].Value.RawValue.Should().Be("1");
        baseElement.Members["ResponseFlags"].ByIndex["Acquire"].IsArrayItem.Should().BeTrue();
        baseElement.Members["LeechScoreArray"].ByIndex["0"]["Value"].Value.RawValue.Should().Be("SelfHealing");
        baseElement.Members["LeechScoreArray"].ByIndex["0"].IsArrayItem.Should().BeTrue();
        baseElement.Members["ImpactLocation"].ByMember["Value"].Value.RawValue.Should().Be("TargetUnitOrPoint");
        baseElement.Members["ImpactLocation"].ByMember["History"].Value.RawValue.Should().Be("Damage");
        baseElement.Members["DamageModifierSource"].ByMember["Value"].Value.RawValue.Should().Be("Caster");
        baseElement.Members["AmountScoreArray"].ByIndex["3"]["Value"].Value.RawValue.Should().Be("MinionDamage");
        baseElement.Members["AmountScoreArray"].ByIndex["3"]["Validator"].Value.RawValue.Should().Be("TargetMinion");
        baseElement.Members["AmountScoreArray"].ByIndex["3"].IsArrayItem.Should().BeTrue();
        baseElement.Members["MultiplicativeModifierArray"].ByIndex["MuradinStormboltSledgehammer"]["Modifier"].Value.RawValue.Should().Be("2.5");

        baseElement.Members["SplashHistory"].IsArray.Should().BeFalse();
        baseElement.Members["ResponseFlags"].IsArray.Should().BeTrue();

        baseElement.IsDefault.Should().BeFalse();
    }

    [TestMethod]
    public void Merge_CostElement_MergedAsNonIndexed()
    {
        // arrange
        StormXmlElement baseElement = XmlReaderHelper.GetStormXmlElement(
            """
            <CWeapon default="1">
              <Cost>
                <Cooldown Link="Weapon/##id##"/>
              </Cost>
            </CWeapon>
            """);

        StormXmlElement element2 = XmlReaderHelper.GetStormXmlElement(
            """
            <CWeaponLegacy default="1" id="StormHeroWeapon">
            </CWeaponLegacy>
            """);

        StormXmlElement element3 = XmlReaderHelper.GetStormXmlElement(
            """
            <CWeaponLegacy default="1" id="StormHeroFastWeapon" parent="StormHeroWeapon">
            </CWeaponLegacy>
            """);

        StormXmlElement element4 = XmlReaderHelper.GetStormXmlElement(
            """
            <CWeaponLegacy id="TracerHeroWeapon" parent="StormHeroFastWeapon">
              <Cost>
                <Vital index="Energy" value="2" />
              </Cost>
            </CWeaponLegacy>
            """);

        // act - each element is the child of the one before it
        baseElement.MergeChild(element2);
        baseElement.MergeChild(element3);
        baseElement.MergeChild(element4);

        // assert
        baseElement.Id.Should().Be("TracerHeroWeapon");
        baseElement.ElementType.Should().Be(StormXmlElementType.Class);
        baseElement.ElementName.Should().Be("WeaponLegacy");
        baseElement.ElementNameWithDeclaration.Should().Be("CWeaponLegacy");
        baseElement.Parent.Should().Be("StormHeroFastWeapon");
        baseElement.IsDefault.Should().BeFalse();
        baseElement.Members["Cost"].IsArray.Should().BeFalse();
        baseElement.Members["Cost"].ByMember["Vital"].ByIndex["Energy"].Value.Should().Be("2");
        baseElement.Members["Cost"].Value.GetString().Should().BeEmpty();
        baseElement.Members["Cost"].ByMember["Cooldown"].ByMember["Link"].Value.RawValue.Should().Be("Weapon/##id##");
        baseElement.Members["Cost"].ByMember["Cooldown"].ByMember["Link"].Value.GetString().Should().Be("Weapon/TracerHeroWeapon");
    }

    [TestMethod]
    public void Merge_LaterDefinitionSetsSingleMemberByIndexZero_ValueIsUpdated()
    {
        // arrange
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement(
            """
            <CAbilEffectInstant id="Hearthstone">
              <CastIntroTime value="6" />
            </CAbilEffectInstant>
            """);

        StormXmlElement mergingElement = XmlReaderHelper.GetStormXmlElement(
            """
            <CAbilEffectInstant id="Hearthstone">
              <CastIntroTime index="0" value="4.5" />
            </CAbilEffectInstant>
            """);

        // act
        element.Merge(mergingElement);

        // assert
        element.Members["CastIntroTime"].IsArray.Should().BeFalse();
        element.Members["CastIntroTime"].Value.RawValue.Should().Be("4.5");
    }

    [TestMethod]
    public void MergeChild_ChildSetsSingleMemberByIndexZero_ValueIsUpdated()
    {
        // arrange
        StormXmlElement parentElement = XmlReaderHelper.GetStormXmlElement(
            """
            <CAbilEffectInstant default="1" id="StormHearthstone">
              <CastIntroTime value="6" />
            </CAbilEffectInstant>
            """);

        StormXmlElement childElement = XmlReaderHelper.GetStormXmlElement(
            """
            <CAbilEffectInstant id="Hearthstone" parent="StormHearthstone">
              <CastIntroTime index="0" value="4.5" />
            </CAbilEffectInstant>
            """);

        // act
        parentElement.MergeChild(childElement);

        // assert
        parentElement.Members["CastIntroTime"].IsArray.Should().BeFalse();
        parentElement.Members["CastIntroTime"].Value.RawValue.Should().Be("4.5");
    }

    [TestMethod]
    public void Members_SingleMemberThenSameMemberByIndexZero_ValueIsTheLaterOne()
    {
        // arrange
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement(
            """
            <CAbilEffectInstant id="Hearthstone">
              <CastIntroTime value="6" />
              <CastIntroTime index="0" value="4.5" />
            </CAbilEffectInstant>
            """);

        // act
        StormXmlArray castIntroTime = element.Members["CastIntroTime"];

        // assert
        castIntroTime.IsArray.Should().BeFalse();
        castIntroTime.Value.RawValue.Should().Be("4.5");
    }

    [TestMethod]
    public void Merge_LaterDefinitionSetsOtherAttributeOfIndexZero_ValueIsKept()
    {
        // arrange
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement("""<CAbilEffectInstant id="Hearthstone"><CastIntroTime value="6" /></CAbilEffectInstant>""");
        StormXmlElement mergingElement = XmlReaderHelper.GetStormXmlElement("""<CAbilEffectInstant id="Hearthstone"><CastIntroTime index="0" Other="1" /></CAbilEffectInstant>""");

        // act
        element.Merge(mergingElement);

        // assert
        element.Members["CastIntroTime"].Value.RawValue.Should().Be("6");
    }

    [TestMethod]
    public void MergeChild_ChildMergedFromTwoDefinitions_EachDefinitionIsMergedInOrder()
    {
        // arrange - the second definition's index="0" is the parent's item, not the item the first definition added with no index
        StormXmlElement parentElement = XmlReaderHelper.GetStormXmlElement("""<CUnit id="ParentUnit"><AbilArray Link="Parent0" /><AbilArray Link="Parent1" /></CUnit>""");
        StormXmlElement childElement = XmlReaderHelper.GetStormXmlElement("""<CUnit id="ChildUnit" parent="ParentUnit"><AbilArray Link="Child2" /></CUnit>""");
        childElement.Merge(XmlReaderHelper.GetStormXmlElement("""<CUnit id="ChildUnit"><AbilArray index="0" Link="Child0" /></CUnit>"""));

        // act
        parentElement.MergeChild(childElement);

        // assert
        parentElement.Id.Should().Be("ChildUnit");
        parentElement.Parent.Should().Be("ParentUnit");
        GetLinks(parentElement.Members["AbilArray"]).Should().Equal("Child0", "Parent1", "Child2");
        parentElement.StormFiles.Should().HaveCount(3);
    }

    [TestMethod]
    public void Merge_ParsedElement_KeepsItsOwnDefinitionToMergeAgain()
    {
        // arrange
        StormXmlElement childElement = XmlReaderHelper.GetStormXmlElement("""<CUnit id="ChildUnit" parent="ParentUnit"><AbilArray Link="Child1" /></CUnit>""");
        childElement.Merge(XmlReaderHelper.GetStormXmlElement("""<CUnit id="ChildUnit"><AbilArray index="0" Link="Child0" /></CUnit>"""));

        StormXmlElement firstParent = XmlReaderHelper.GetStormXmlElement("""<CUnit id="ParentUnit"><AbilArray Link="Parent0" /></CUnit>""");
        StormXmlElement secondParent = XmlReaderHelper.GetStormXmlElement("""<CUnit id="ParentUnit"><AbilArray Link="Parent0" /></CUnit>""");

        // act
        firstParent.MergeChild(childElement);
        secondParent.MergeChild(childElement);

        // assert - the merged element itself is its definitions merged together
        GetLinks(childElement.Members["AbilArray"]).Should().Equal("Child0");
        childElement.StormFiles.Should().HaveCount(2);
        GetLinks(firstParent.Members["AbilArray"]).Should().Equal("Child0", "Child1");
        GetLinks(secondParent.Members["AbilArray"]).Should().Equal("Child0", "Child1");
    }

    [TestMethod]
    public void Merge_OtherMergedFromTwoDefinitions_EachDefinitionIsMergedInOrder()
    {
        // arrange - like a map layer (two map mods) merged over the base layer
        StormXmlElement baseElement = XmlReaderHelper.GetStormXmlElement("""<CUnit id="Unit"><AbilArray Link="Base0" /><AbilArray Link="Base1" /></CUnit>""");
        StormXmlElement mapElement = XmlReaderHelper.GetStormXmlElement("""<CUnit id="Unit"><AbilArray Link="Map2" /></CUnit>""");
        mapElement.Merge(XmlReaderHelper.GetStormXmlElement("""<CUnit id="Unit"><AbilArray index="0" Link="Map0" /></CUnit>"""));

        // act
        baseElement.Merge(mapElement);

        // assert
        GetLinks(baseElement.Members["AbilArray"]).Should().Equal("Map0", "Base1", "Map2");
        baseElement.StormFiles.Should().HaveCount(3);
    }

    [TestMethod]
    public void MergeChild_ChildHasArrayItemsWithNoIndex_ItemsAreAddedAfterParentItems()
    {
        // arrange
        StormXmlElement parentElement = XmlReaderHelper.GetStormXmlElement(
            """
            <CEffectDamage default="1" id="StormDamage">
              <AmountScoreArray Validator="IsHero" Value="HeroDamage" />
              <AmountScoreArray Validator="TargetMinion" Value="MinionDamage" />
            </CEffectDamage>
            """);

        StormXmlElement childElement = XmlReaderHelper.GetStormXmlElement(
            """
            <CEffectDamage id="ChildDamage" parent="StormDamage">
              <AmountScoreArray index="1" Value="SiegeDamage" />
              <AmountScoreArray Value="SummonDamage" />
            </CEffectDamage>
            """);

        // act
        parentElement.MergeChild(childElement);

        // assert
        StormXmlArray amountScoreArray = parentElement.Members["AmountScoreArray"];

        amountScoreArray.GetIndexes().Should().Equal("0", "1", "2");
        amountScoreArray.ByIndex[0]["Validator"].Value.RawValue.Should().Be("IsHero");
        amountScoreArray.ByIndex[0]["Value"].Value.RawValue.Should().Be("HeroDamage");
        amountScoreArray.ByIndex[1]["Validator"].Value.RawValue.Should().Be("TargetMinion");
        amountScoreArray.ByIndex[1]["Value"].Value.RawValue.Should().Be("SiegeDamage");
        amountScoreArray.ByIndex[2].ContainsMember("Validator").Should().BeFalse();
        amountScoreArray.ByIndex[2]["Value"].Value.RawValue.Should().Be("SummonDamage");
    }

    [TestMethod]
    public void MergeChild_DefaultChainThenTwoNonDefaultElements_IdTokenUsesFirstNonDefaultId()
    {
        // arrange
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement(
            """
            <CButton default="1">
              <Tooltip value="Button/Tooltip/##id##" />
            </CButton>
            """);

        StormXmlElement[] children =
        [
            XmlReaderHelper.GetStormXmlElement("""<CButton default="1" id="StormButtonParent" />"""),
            XmlReaderHelper.GetStormXmlElement("""<CButton default="1" id="StormButtonParentTrait" parent="StormButtonParent" />"""),
            XmlReaderHelper.GetStormXmlElement("""<CButton id="MuradinSecondWind" parent="StormButtonParentTrait" />"""),
            XmlReaderHelper.GetStormXmlElement("""<CButton id="MuradinSecondWindActivateable" parent="MuradinSecondWind" />"""),
        ];

        // act - each element is the child of the one before it
        foreach (StormXmlElement child in children)
            element.MergeChild(child);

        // assert
        element.Id.Should().Be("MuradinSecondWindActivateable");
        element.Members["Tooltip"].Value.GetString().Should().Be("Button/Tooltip/MuradinSecondWind");
        element.Members["Tooltip"].Value.RawValue.Should().Be("Button/Tooltip/##id##");
    }

    [TestMethod]
    public void MergeChild_DefaultChildOfNonDefaultElement_IdTokenUsesNonDefaultId()
    {
        // arrange - the value is already set up in MuradinSecondWind, so a default child of it does not change it
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement(
            """
            <CButton default="1">
              <Tooltip value="Button/Tooltip/##id##" />
            </CButton>
            """);

        element.MergeChild(XmlReaderHelper.GetStormXmlElement("""<CButton id="MuradinSecondWind" />"""));

        // act
        element.MergeChild(XmlReaderHelper.GetStormXmlElement("""<CButton default="1" id="MuradinSecondWindActivateable" parent="MuradinSecondWind" />"""));

        // assert
        element.Members["Tooltip"].Value.GetString().Should().Be("Button/Tooltip/MuradinSecondWind");
    }

    [TestMethod]
    public void MergeChild_NonDefaultParentWithNestedIdToken_NestedValueUsesParentId()
    {
        // arrange
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement(
            """
            <CWeapon default="1">
              <Cost>
                <Cooldown Link="Weapon/##id##" />
              </Cost>
            </CWeapon>
            """);

        element.MergeChild(XmlReaderHelper.GetStormXmlElement("""<CWeaponLegacy id="ParentWeapon" />"""));

        // act
        element.MergeChild(XmlReaderHelper.GetStormXmlElement("""<CWeaponLegacy id="ChildWeapon" parent="ParentWeapon" />"""));

        // assert
        element.Members["Cost"].ByMember["Cooldown"].ByMember["Link"].Value.GetString().Should().Be("Weapon/ParentWeapon");
    }

    [TestMethod]
    public void MergeChild_ChildOfNonDefaultParentIsCloned_CloneKeepsParentId()
    {
        // arrange
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement(
            """
            <CButton default="1">
              <Tooltip value="Button/Tooltip/##id##" />
            </CButton>
            """);

        element.MergeChild(XmlReaderHelper.GetStormXmlElement("""<CButton id="SummonMount" />"""));
        element.MergeChild(XmlReaderHelper.GetStormXmlElement("""<CButton id="AmazonWarTravelerSummonMount" parent="SummonMount" />"""));

        // act
        StormXmlElement clone = element.Clone();

        // assert
        clone.Members["Tooltip"].Value.GetString().Should().Be("Button/Tooltip/SummonMount");
    }

    [TestMethod]
    public void Merge_LaterDefinitionOfNonDefaultElement_IdTokenUsesItsId()
    {
        // arrange - a later definition of the same element (not a child) does not fix ##id##
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement(
            """
            <CButton id="SummonMount">
              <Tooltip value="Button/Tooltip/##id##" />
            </CButton>
            """);

        // act
        element.Merge(XmlReaderHelper.GetStormXmlElement("""<CButton id="SummonMount"><Name value="Button/Name/##id##" /></CButton>"""));

        // assert
        element.Members["Tooltip"].Value.GetString().Should().Be("Button/Tooltip/SummonMount");
        element.Members["Name"].Value.GetString().Should().Be("Button/Name/SummonMount");
    }

    [TestMethod]
    public void Merge_ElementWithTheSameValueForIdAndParent_MembersAreMerged()
    {
        // arrange
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement(
            """
            <CLootChest default="1" id="LootChestChristmas2018Common" parent="LootChestChristmas2018Parent">
              <Other value="10" />
              <MaxRerolls value="2" />
            </CLootChest>
            """);

        StormXmlElement mergingElement = XmlReaderHelper.GetStormXmlElement(
            """
            <CLootChest id="LootChestChristmas2018Common" parent="LootChestChristmas2018Common">
              <MaxRerolls value="3" />
            </CLootChest>
            """);

        // act
        element.Merge(mergingElement);

        // assert
        element.ElementName.Should().Be("LootChest");
        element.Id.Should().Be("LootChestChristmas2018Common");
        element.Parent.Should().Be("LootChestChristmas2018Parent");
        element.Members["id"].Value.RawValue.Should().Be("LootChestChristmas2018Common");
        element.Members["parent"].Value.RawValue.Should().Be("LootChestChristmas2018Parent");
        element.IsDefault.Should().BeFalse();
        element.Members.ContainsMember("default").Should().BeFalse();
    }

    [TestMethod]
    public void Merge_ElementWithTheSameValueForIdAndParentAndNoPreviousParent_ParentMemberIsNotAdded()
    {
        // arrange
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement(
            """
        <CLootChest default="1" id="LootChestChristmas2018Common">
          <MaxRerolls value="2" />
        </CLootChest>
        """);

        StormXmlElement mergingElement = XmlReaderHelper.GetStormXmlElement(
            """
        <CLootChest id="LootChestChristmas2018Common" parent="LootChestChristmas2018Common">
          <MaxRerolls value="3" />
        </CLootChest>
        """);

        // act
        element.Merge(mergingElement);

        // assert
        element.Id.Should().Be("LootChestChristmas2018Common");
        element.Parent.Should().BeNull();
        element.HasParent.Should().BeFalse();
        element.Members.ContainsMember("parent").Should().BeFalse();
        element.Members["MaxRerolls"].Value.RawValue.Should().Be("3");
        element.IsDefault.Should().BeFalse();
        element.Members.ContainsMember("default").Should().BeFalse();
    }

    [TestMethod]
    public void Merge_ElementWithTheSameValueForIdAndParentAndItsOwnDefault_KeepsIsDefault()
    {
        // arrange
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement("""<CLootChest default="1" id="LootChestCommon" parent="LootChestParent" />""");
        StormXmlElement mergingElement = XmlReaderHelper.GetStormXmlElement("""<CLootChest default="1" id="LootChestCommon" parent="LootChestCommon" />""");

        // act
        element.Merge(mergingElement);

        // assert
        element.IsDefault.Should().BeTrue();
        element.Parent.Should().Be("LootChestParent");
    }

    [TestMethod]
    public void Merge_LaterDefinitionWithoutParent_KeepsParent()
    {
        // arrange - an override (e.g. in a map's stormmod) that leaves out the parent
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement(
            """
            <CEffectDamage id="ChildDamage" parent="ParentDamage">
              <Amount value="120" />
            </CEffectDamage>
            """);

        StormXmlElement mergingElement = XmlReaderHelper.GetStormXmlElement(
            """
            <CEffectDamage id="ChildDamage">
              <Amount value="150" />
            </CEffectDamage>
            """);

        // act
        element.Merge(mergingElement);

        // assert
        element.Id.Should().Be("ChildDamage");
        element.Parent.Should().Be("ParentDamage");
        element.HasParent.Should().BeTrue();
        element.Members["parent"].Value.RawValue.Should().Be("ParentDamage");
        element.Members["Amount"].Value.RawValue.Should().Be("150");
    }

    [TestMethod]
    public void Merge_LaterDefinitionWithDifferentParent_UsesNewParent()
    {
        // arrange
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement("""<CEffectDamage id="ChildDamage" parent="ParentDamage" />""");
        StormXmlElement mergingElement = XmlReaderHelper.GetStormXmlElement("""<CEffectDamage id="ChildDamage" parent="OtherParentDamage" />""");

        // act
        element.Merge(mergingElement);

        // assert
        element.Parent.Should().Be("OtherParentDamage");
        element.HasParent.Should().BeTrue();
    }

    [TestMethod]
    public void Merge_LaterDefinitionWithParent_AddsParent()
    {
        // arrange
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement("""<CEffectDamage id="ChildDamage" />""");
        StormXmlElement mergingElement = XmlReaderHelper.GetStormXmlElement("""<CEffectDamage id="ChildDamage" parent="ParentDamage" />""");

        // act
        element.Merge(mergingElement);

        // assert
        element.Parent.Should().Be("ParentDamage");
        element.HasParent.Should().BeTrue();
    }

    [TestMethod]
    public void Merge_LaterDefinitionWithoutDefault_KeepsIsDefault()
    {
        // arrange
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement("""<CEffectDamage default="1" id="StormDamage" />""");
        StormXmlElement mergingElement = XmlReaderHelper.GetStormXmlElement("""<CEffectDamage id="StormDamage"><Amount value="1" /></CEffectDamage>""");

        // act
        element.Merge(mergingElement);

        // assert
        element.IsDefault.Should().BeTrue();
    }

    [TestMethod]
    public void MergeChild_ChildWithIdAndParent_UsesChildAttributes()
    {
        // arrange
        StormXmlElement parentElement = XmlReaderHelper.GetStormXmlElement(
            """
            <CEffectDamage default="1" id="ParentDamage" parent="GrandparentDamage">
              <Kind value="Spell" />
            </CEffectDamage>
            """);

        StormXmlElement childElement = XmlReaderHelper.GetStormXmlElement(
            """
            <CEffectDamage id="ChildDamage" parent="ParentDamage">
              <Amount value="120" />
            </CEffectDamage>
            """);

        // act
        parentElement.MergeChild(childElement);

        // assert
        parentElement.Id.Should().Be("ChildDamage");
        parentElement.Parent.Should().Be("ParentDamage");
        parentElement.IsDefault.Should().BeFalse();
        parentElement.Members["Kind"].Value.RawValue.Should().Be("Spell");
        parentElement.Members["Amount"].Value.RawValue.Should().Be("120");
    }

    [TestMethod]
    public void MergeChild_ChildWithoutParentIntoDefaultElement_HasNoParent()
    {
        // arrange - the top of a parent chain is merged into its default element
        StormXmlElement defaultElement = XmlReaderHelper.GetStormXmlElement("""<CEffectDamage default="1"><Death value="Normal" /></CEffectDamage>""");
        StormXmlElement element = XmlReaderHelper.GetStormXmlElement("""<CEffectDamage id="TopDamage"><Amount value="5" /></CEffectDamage>""");

        // act
        defaultElement.MergeChild(element);

        // assert
        defaultElement.Id.Should().Be("TopDamage");
        defaultElement.HasParent.Should().BeFalse();
        defaultElement.IsDefault.Should().BeFalse();
        defaultElement.Members["Death"].Value.RawValue.Should().Be("Normal");
    }

    // the Link of each item of an array, in index order (null for an item with no Link)
    private static List<string?> GetLinks(StormXmlArray array)
    {
        return [.. array.GetIndexes().Select(index => array.ByIndex[index].TryGetMember("Link", out StormXmlArray? link) ? link.Value.GetString() : null)];
    }
}
