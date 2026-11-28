namespace Heroes.StormData.Xml.Elements.Tests;

[TestClass]
public sealed class StormXmlRawElementTests
{
    [TestMethod]
    public void AddAttribute_Attributes_KeepsDocumentOrder()
    {
        // arrange
        StormXmlRawElement rawElement = new();
        rawElement.Begin("CUnit");

        // act
        rawElement.AddAttribute(null, "CUnit", "id", "HeroAlarak");
        rawElement.AddAttribute("CUnit", "AbilArray", "Link", "AlarakDiscordStrike");
        rawElement.AddAttribute("CardLayouts", "LayoutButtons", "AbilCmd", "AlarakSadism,Execute");
        rawElement.AddAttribute("CUnit", "AbilArray", "Link", "AlarakLightningSurge");

        // assert
        rawElement.Name.Should().Be("CUnit");
        rawElement.Attributes.ToArray().Should().Equal(
            new StormXmlRawAttribute(null, "CUnit", "id", "HeroAlarak"),
            new StormXmlRawAttribute("CUnit", "AbilArray", "Link", "AlarakDiscordStrike"),
            new StormXmlRawAttribute("CardLayouts", "LayoutButtons", "AbilCmd", "AlarakSadism,Execute"),
            new StormXmlRawAttribute("CUnit", "AbilArray", "Link", "AlarakLightningSurge"));
    }

    [TestMethod]
    public void AddToken_Tokens_KeepsDocumentOrder()
    {
        // arrange
        StormXmlRawElement rawElement = new();
        rawElement.Begin("CActorRange");

        // act
        rawElement.AddToken("abil", string.Empty);
        rawElement.AddToken("queryAbil", "attack");

        // assert
        rawElement.Tokens.Should().Equal(new KeyValuePair<string, string>("abil", string.Empty), new KeyValuePair<string, string>("queryAbil", "attack"));
    }

    [TestMethod]
    public void Begin_AfterAnotherElement_ClearsAttributesAndTokens()
    {
        // arrange
        StormXmlRawElement rawElement = new();
        rawElement.Begin("CActorRange");
        rawElement.AddAttribute(null, "CActorRange", "id", "RangeAbil");
        rawElement.AddToken("abil", string.Empty);

        // act
        rawElement.Begin("CUnit");

        // assert
        rawElement.Name.Should().Be("CUnit");
        rawElement.Attributes.IsEmpty.Should().BeTrue();
        rawElement.Tokens.Should().BeEmpty();
    }
}
