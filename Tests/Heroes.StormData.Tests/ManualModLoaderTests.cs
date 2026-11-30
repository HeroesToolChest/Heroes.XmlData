using System.Xml.Linq;

namespace Heroes.StormData.Tests;

[TestClass]
public sealed class ManualModLoaderTests
{
    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" ")]
    public void Constructor_NameIsNullOrWhiteSpace_ThrowsArgumentException(string? name)
    {
        // act
        Action act = () => _ = new ManualModLoader(name!);

        // assert
        act.Should().Throw<ArgumentException>();
    }

    [TestMethod]
    public void AddElements_Fragment_AddsEachElement()
    {
        // arrange
        ManualModLoader manualModLoader = new("test");

        // act
        manualModLoader.AddElements("""<CUnit id="A" /><!-- comment --><CUnit id="B" />""");

        // assert
        manualModLoader.ElementGroups.Should().ContainSingle().Which.Select(x => x.Attribute("id")!.Value).Should().Equal("A", "B");
    }

    [TestMethod]
    public void AddElements_CatalogDocument_AddsTheChildElements()
    {
        // arrange
        ManualModLoader manualModLoader = new("test");

        // act
        manualModLoader.AddElements(
            """
            <?xml version="1.0" encoding="us-ascii"?>
            <Catalog>
              <CUnit id="A" />
              <CUnit id="B" />
            </Catalog>
            """);

        // assert
        manualModLoader.ElementGroups.Should().ContainSingle().Which.Select(x => x.Attribute("id")!.Value).Should().Equal("A", "B");
    }

    [TestMethod]
    public void AddElements_SingleElementThatIsNotCatalog_AddsTheElementItself()
    {
        // arrange
        ManualModLoader manualModLoader = new("test");

        // act
        manualModLoader.AddElements("""<CUnit id="A"><LifeMax value="1" /></CUnit>""");

        // assert
        manualModLoader.ElementGroups.Should().ContainSingle().Which.Should().ContainSingle().Which.Name.LocalName.Should().Be("CUnit");
    }

    [TestMethod]
    public void AddElements_NotValidXml_ThrowsXmlException()
    {
        // arrange
        ManualModLoader manualModLoader = new("test");

        // act
        Action act = () => manualModLoader.AddElements("<CUnit id=\"A\">");

        // assert
        act.Should().Throw<XmlException>();
        manualModLoader.ElementGroups.Should().BeEmpty();
    }

    [TestMethod]
    public void AddElements_CalledTwice_AddsTwoGroups()
    {
        // arrange
        ManualModLoader manualModLoader = new("test");

        // act
        manualModLoader
            .AddElements([XElement.Parse("""<CUnit id="A" />""")])
            .AddElements([XElement.Parse("""<CUnit id="B" />""")]);

        // assert
        manualModLoader.ElementGroups.Should().HaveCount(2);
    }

    [TestMethod]
    public void AddStormStyleElements_StyleFileDocument_AddsTheChildElements()
    {
        // arrange
        ManualModLoader manualModLoader = new("test");

        // act
        manualModLoader.AddStormStyleElements(
            """
            <StyleFile>
              <Constant name="ColorRed" val="ff0000" />
              <Style name="Red" textcolor="#ColorRed" />
            </StyleFile>
            """);

        // assert
        manualModLoader.StormStyleElementGroups.Should().ContainSingle().Which.Select(x => x.Name.LocalName).Should().Equal("Constant", "Style");
    }

    [TestMethod]
    public void AddGameStrings_SameLocaleTwice_AddsToTheSameLocale()
    {
        // arrange
        ManualModLoader manualModLoader = new("test");

        // act
        manualModLoader
            .AddGameStrings(["a=1"], StormLocale.ENUS)
            .AddGameStrings(["b=2"], StormLocale.ENUS)
            .AddGameStrings(["c=3"], StormLocale.DEDE);

        // assert
        manualModLoader.GameStringsByLocale[StormLocale.ENUS].Should().Equal("a=1", "b=2");
        manualModLoader.GameStringsByLocale[StormLocale.DEDE].Should().Equal("c=3");
    }

    [TestMethod]
    public void AddGameStrings_LocaleNotDefined_ThrowsArgumentOutOfRangeException()
    {
        // arrange
        ManualModLoader manualModLoader = new("test");

        // act
        Action act = () => manualModLoader.AddGameStrings(["a=1"], (StormLocale)999);

        // assert
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [TestMethod]
    [DataRow("")]
    [DataRow(" ")]
    [DataRow(null)]
    public void AddAssetFilePaths_PathIsNullOrWhiteSpace_ThrowsArgumentExceptionAndAddsNone(string? path)
    {
        // arrange
        ManualModLoader manualModLoader = new("test");

        // act
        Action act = () => manualModLoader.AddAssetFilePaths(["assets/a.dds", path!]);

        // assert
        act.Should().Throw<ArgumentException>();
        manualModLoader.AssetFilePaths.Should().BeEmpty();
    }

    [TestMethod]
    public void AddLayoutFilePaths_PathIsWhiteSpace_ThrowsArgumentException()
    {
        // arrange
        ManualModLoader manualModLoader = new("test");

        // act
        Action act = () => manualModLoader.AddLayoutFilePaths([" "]);

        // assert
        act.Should().Throw<ArgumentException>();
    }
}
