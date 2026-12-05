namespace Heroes.StormData.Cache.Elements.Tests;

[TestClass]
public class ElementLayersTests
{
    [TestMethod]
    public void Constructor_LayerElements_SetsProperties()
    {
        // arrange
        StormXmlElement baseElement = GetUnit("""<CUnit id="HeroUnit" />""");
        StormXmlElement customElement = GetUnit("""<CUnit id="HeroUnit" />""");

        // act
        ElementLayers elementLayers = new(baseElement, null, customElement);

        // assert
        elementLayers.Base.Should().BeSameAs(baseElement);
        elementLayers.Map.Should().BeNull();
        elementLayers.Custom.Should().BeSameAs(customElement);
    }

    [TestMethod]
    public void Merge_NoLayers_ReturnsNull()
    {
        // arrange
        ElementLayers elementLayers = new(null, null, null);

        // act
        StormXmlElement? result = elementLayers.Merge(out bool isCopy);

        // assert
        result.Should().BeNull();
        isCopy.Should().BeFalse();
    }

    [TestMethod]
    public void Merge_DefaultInstance_ReturnsNull()
    {
        // arrange
        ElementLayers elementLayers = default;

        // act
        StormXmlElement? result = elementLayers.Merge(out bool isCopy);

        // assert
        result.Should().BeNull();
        isCopy.Should().BeFalse();
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(2)]
    public void Merge_OnlyOneLayer_ReturnsStoredInstance(int layer)
    {
        // arrange
        StormXmlElement element = GetUnit("""<CUnit id="HeroUnit"><Speed value="1" /></CUnit>""");

        ElementLayers elementLayers = new(layer == 0 ? element : null, layer == 1 ? element : null, layer == 2 ? element : null);

        // act
        StormXmlElement? result = elementLayers.Merge(out bool isCopy);

        // assert
        result.Should().BeSameAs(element);
        isCopy.Should().BeFalse();
    }

    [TestMethod]
    public void Merge_BaseAndCustom_ReturnsCopyWithCustomValues()
    {
        // arrange
        StormXmlElement baseElement = GetUnit("""<CUnit id="HeroUnit"><Speed value="1" /><LifeMax value="100" /></CUnit>""");
        StormXmlElement customElement = GetUnit("""<CUnit id="HeroUnit"><Speed value="3" /></CUnit>""");

        ElementLayers elementLayers = new(baseElement, null, customElement);

        // act
        StormXmlElement? result = elementLayers.Merge(out bool isCopy);

        // assert
        result.Should().NotBeNull();
        result.Should().NotBeSameAs(baseElement);
        result.Should().NotBeSameAs(customElement);
        isCopy.Should().BeTrue();
        result.Members["Speed"].Value.GetString().Should().Be("3");
        result.Members["LifeMax"].Value.GetString().Should().Be("100");
    }

    [TestMethod]
    public void Merge_AllLayers_MergesBaseThenMapThenCustom()
    {
        // arrange
        ElementLayers elementLayers = new(
            GetUnit("""<CUnit id="HeroUnit"><Speed value="1" /><LifeMax value="100" /><AbilArray Link="Base0" /></CUnit>"""),
            GetUnit("""<CUnit id="HeroUnit"><Speed value="2" /><LifeMax value="200" /><AbilArray Link="Map1" /></CUnit>"""),
            GetUnit("""<CUnit id="HeroUnit"><Speed value="3" /><AbilArray index="0" Link="Custom0" /></CUnit>"""));

        // act
        StormXmlElement? result = elementLayers.Merge(out bool isCopy);

        // assert
        result.Should().NotBeNull();
        isCopy.Should().BeTrue();
        result.Members["Speed"].Value.GetString().Should().Be("3");
        result.Members["LifeMax"].Value.GetString().Should().Be("200");
        GetLinks(result.Members["AbilArray"]).Should().Equal("Custom0", "Map1");
    }

    [TestMethod]
    public void Merge_HigherLayerHasNoParentAttribute_KeepsParent()
    {
        // arrange
        ElementLayers elementLayers = new(
            GetUnit("""<CUnit id="ChildUnit" parent="ParentUnit" />"""),
            null,
            GetUnit("""<CUnit id="ChildUnit"><Speed value="3" /></CUnit>"""));

        // act
        StormXmlElement? result = elementLayers.Merge(out _);

        // assert
        result.Should().NotBeNull();
        result.Id.Should().Be("ChildUnit");
        result.Parent.Should().Be("ParentUnit");
    }

    [TestMethod]
    public void Merge_MultipleLayers_DoesNotModifyLayerElements()
    {
        // arrange
        StormXmlElement baseElement = GetUnit("""<CUnit id="HeroUnit"><Speed value="1" /></CUnit>""");
        StormXmlElement customElement = GetUnit("""<CUnit id="HeroUnit"><LifeMax value="300" /></CUnit>""");

        ElementLayers elementLayers = new(baseElement, null, customElement);

        // act
        _ = elementLayers.Merge(out _);

        // assert
        baseElement.Members.ContainsMember("LifeMax").Should().BeFalse();
        baseElement.StormFiles.Should().ContainSingle();
        customElement.Members.ContainsMember("Speed").Should().BeFalse();
        customElement.StormFiles.Should().ContainSingle();
    }

    [TestMethod]
    public void MergeAsChildInto_NoLayers_DoesNotChangeParent()
    {
        // arrange
        StormXmlElement parentElement = GetUnit("""<CUnit id="ParentUnit"><Speed value="1" /></CUnit>""");

        ElementLayers elementLayers = new(null, null, null);

        // act
        elementLayers.MergeAsChildInto(parentElement);

        // assert
        parentElement.Id.Should().Be("ParentUnit");
        parentElement.Members["Speed"].Value.GetString().Should().Be("1");
        parentElement.StormFiles.Should().ContainSingle();
    }

    [TestMethod]
    public void MergeAsChildInto_OnlyBase_ChildValuesOverrideParentValues()
    {
        // arrange
        StormXmlElement parentElement = GetUnit("""<CUnit id="ParentUnit"><Speed value="1" /><LifeMax value="100" /></CUnit>""");

        ElementLayers elementLayers = new(GetUnit("""<CUnit id="ChildUnit" parent="ParentUnit"><Speed value="2" /></CUnit>"""), null, null);

        // act
        elementLayers.MergeAsChildInto(parentElement);

        // assert
        parentElement.Id.Should().Be("ChildUnit");
        parentElement.Parent.Should().Be("ParentUnit");
        parentElement.Members["Speed"].Value.GetString().Should().Be("2");
        parentElement.Members["LifeMax"].Value.GetString().Should().Be("100");
    }

    [TestMethod]
    public void MergeAsChildInto_ParentIsDefaultElement_ResultIsNotDefault()
    {
        // arrange
        StormXmlElement defaultElement = GetUnit("""<CUnit default="1"><Speed value="1" /></CUnit>""");

        ElementLayers elementLayers = new(
            GetUnit("""<CUnit id="HeroUnit"><LifeMax value="100" /></CUnit>"""),
            null,
            GetUnit("""<CUnit id="HeroUnit"><LifeMax value="300" /></CUnit>"""));

        // act
        elementLayers.MergeAsChildInto(defaultElement);

        // assert
        defaultElement.Id.Should().Be("HeroUnit");
        defaultElement.IsDefault.Should().BeFalse();
        defaultElement.Members.ContainsMember("default").Should().BeFalse();
        defaultElement.Members["Speed"].Value.GetString().Should().Be("1");
        defaultElement.Members["LifeMax"].Value.GetString().Should().Be("300");
    }

    [TestMethod]
    public void MergeAsChildInto_HigherLayersHaveIndexes_IndexesReferToArrayWithParentItems()
    {
        // arrange
        StormXmlElement parentElement = GetUnit("""<CUnit id="ParentUnit"><AbilArray Link="Parent0" /><AbilArray Link="Parent1" /></CUnit>""");

        ElementLayers elementLayers = new(
            GetUnit("""<CUnit id="ChildUnit" parent="ParentUnit"><AbilArray Link="Child2" /></CUnit>"""),
            GetUnit("""<CUnit id="ChildUnit"><AbilArray index="1" Link="Map1" /></CUnit>"""),
            GetUnit("""<CUnit id="ChildUnit"><AbilArray index="2" Link="Custom2" /><AbilArray Link="Custom3" /></CUnit>"""));

        // act
        elementLayers.MergeAsChildInto(parentElement);

        // assert
        GetLinks(parentElement.Members["AbilArray"]).Should().Equal("Parent0", "Map1", "Custom2", "Custom3");
    }

    [TestMethod]
    public void MergeAsChildInto_NoBaseLayer_FirstHigherLayerIsMergedAsChild()
    {
        // arrange
        StormXmlElement defaultElement = GetUnit("""<CUnit default="1"><AbilArray Link="Default0" /></CUnit>""");

        ElementLayers elementLayers = new(
            null,
            GetUnit("""<CUnit id="MapUnit"><AbilArray Link="Map1" /></CUnit>"""),
            GetUnit("""<CUnit id="MapUnit"><AbilArray index="1" Link="Custom1" /></CUnit>"""));

        // act
        elementLayers.MergeAsChildInto(defaultElement);

        // assert
        defaultElement.Id.Should().Be("MapUnit");
        defaultElement.IsDefault.Should().BeFalse();
        GetLinks(defaultElement.Members["AbilArray"]).Should().Equal("Default0", "Custom1");
    }

    [TestMethod]
    public void MergeAsChildInto_HigherLayerHasNoParentAttribute_KeepsChildParent()
    {
        // arrange
        StormXmlElement parentElement = GetUnit("""<CUnit id="ParentUnit" parent="GrandparentUnit" />""");

        ElementLayers elementLayers = new(
            GetUnit("""<CUnit id="ChildUnit" parent="ParentUnit" />"""),
            null,
            GetUnit("""<CUnit id="ChildUnit"><Speed value="3" /></CUnit>"""));

        // act
        elementLayers.MergeAsChildInto(parentElement);

        // assert
        parentElement.Id.Should().Be("ChildUnit");
        parentElement.Parent.Should().Be("ParentUnit");
    }

    [TestMethod]
    public void MergeAsChildInto_ChildHasNoParentAttribute_ResultHasNoParent()
    {
        // arrange - the element at the top of a parent chain, merged into its default element, which here has a parent attribute
        StormXmlElement defaultElement = GetUnit("""<CUnit default="1" parent="SomeUnit" />""");

        ElementLayers elementLayers = new(GetUnit("""<CUnit id="HeroUnit" />"""), null, GetUnit("""<CUnit id="HeroUnit"><Speed value="3" /></CUnit>"""));

        // act
        elementLayers.MergeAsChildInto(defaultElement);

        // assert
        defaultElement.HasParent.Should().BeFalse();
        defaultElement.Members.ContainsMember("parent").Should().BeFalse();
    }

    [TestMethod]
    public void MergeAsChildInto_HigherLayerChangesParentAttribute_UsesHigherLayerParent()
    {
        // arrange
        StormXmlElement parentElement = GetUnit("""<CUnit id="OtherParentUnit" />""");

        ElementLayers elementLayers = new(
            GetUnit("""<CUnit id="ChildUnit" parent="ParentUnit" />"""),
            null,
            GetUnit("""<CUnit id="ChildUnit" parent="OtherParentUnit" />"""));

        // act
        elementLayers.MergeAsChildInto(parentElement);

        // assert
        parentElement.Parent.Should().Be("OtherParentUnit");
    }

    [TestMethod]
    public void MergeAsChildInto_AllLayers_AddsStormFilesOfEachLayer()
    {
        // arrange
        StormXmlElement parentElement = GetUnit("""<CUnit id="ParentUnit" />""");

        ElementLayers elementLayers = new(
            GetUnit("""<CUnit id="ChildUnit" parent="ParentUnit" />"""),
            GetUnit("""<CUnit id="ChildUnit" />"""),
            GetUnit("""<CUnit id="ChildUnit" />"""));

        // act
        elementLayers.MergeAsChildInto(parentElement);

        // assert
        parentElement.StormFiles.Should().HaveCount(4);
    }

    [TestMethod]
    public void MergeAsChildInto_MultipleLayers_DoesNotModifyLayerElements()
    {
        // arrange
        StormXmlElement parentElement = GetUnit("""<CUnit id="ParentUnit"><AbilArray Link="Parent0" /><Speed value="1" /></CUnit>""");
        StormXmlElement baseElement = GetUnit("""<CUnit id="ChildUnit" parent="ParentUnit"><AbilArray Link="Child1" /></CUnit>""");
        StormXmlElement customElement = GetUnit("""<CUnit id="ChildUnit"><AbilArray index="1" Link="Custom1" /></CUnit>""");

        List<string?> customLinks = GetLinks(customElement.Members["AbilArray"]);

        ElementLayers elementLayers = new(baseElement, null, customElement);

        // act
        elementLayers.MergeAsChildInto(parentElement);

        // assert
        GetLinks(parentElement.Members["AbilArray"]).Should().Equal("Parent0", "Custom1");

        GetLinks(baseElement.Members["AbilArray"]).Should().Equal("Child1");
        baseElement.Members.ContainsMember("Speed").Should().BeFalse();
        baseElement.Parent.Should().Be("ParentUnit");
        baseElement.StormFiles.Should().ContainSingle();

        GetLinks(customElement.Members["AbilArray"]).Should().Equal(customLinks);
        customElement.Members.ContainsMember("Speed").Should().BeFalse();
        customElement.HasParent.Should().BeFalse();
        customElement.StormFiles.Should().ContainSingle();
    }

    private static StormXmlElement GetUnit(string xml) => XmlReaderHelper.GetStormXmlElement(xml);

    // the Link of each item of an array, in index order (null for an item with no Link)
    private static List<string?> GetLinks(StormXmlArray array)
    {
        return [.. array.GetIndexes().Select(index => array.ByIndex[index].TryGetMember("Link", out StormXmlArray? link) ? link.Value.GetString() : null)];
    }
}
