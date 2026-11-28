namespace Heroes.StormData.Xml.Parsing.Tests;

[TestClass]
public sealed class StormXmlTokenReplacerTests
{
    private readonly Dictionary<string, string> _tokenValues = new(StringComparer.Ordinal)
    {
        ["abil"] = "AlarakDiscordStrike",
        ["id"] = "AlarakRange",
        ["empty"] = string.Empty,
        ["nested"] = "##abil##",
    };

    [TestMethod]
    [DataRow("")]
    [DataRow("AlarakDiscordStrike")]
    [DataRow("#abil#")]
    [DataRow("##abil")]
    [DataRow("##missing##")]
    [DataRow("##missing## and ##other##")]
    [DataRow("####")]
    [DataRow("##")]
    public void Replace_NoTokenReplaced_ReturnsSameInstance(string value)
    {
        // act
        string result = StormXmlTokenReplacer.Replace(value, _tokenValues);

        // assert
        result.Should().BeSameAs(value);
    }

    [TestMethod]
    [DataRow("##abil##", "AlarakDiscordStrike")]
    [DataRow("##abil##,Execute", "AlarakDiscordStrike,Execute")]
    [DataRow("Abil,##abil##,Cost[0]", "Abil,AlarakDiscordStrike,Cost[0]")]
    [DataRow("##id##Cast", "AlarakRangeCast")]
    [DataRow("##abil####id##", "AlarakDiscordStrikeAlarakRange")]
    [DataRow("##abil##-##abil##", "AlarakDiscordStrike-AlarakDiscordStrike")]
    [DataRow("##missing## ##abil##", "##missing## AlarakDiscordStrike")]
    [DataRow("##abil## then ## unclosed", "AlarakDiscordStrike then ## unclosed")]
    [DataRow("#1 ##abil##", "#1 AlarakDiscordStrike")]
    [DataRow("###abil##", "AlarakDiscordStrike")]
    [DataRow("a##empty##b", "ab")]
    public void Replace_HasTokens_ReplacesTokensThatHaveAValue(string value, string expected)
    {
        // act
        string result = StormXmlTokenReplacer.Replace(value, _tokenValues);

        // assert
        result.Should().Be(expected);
    }

    [TestMethod]
    public void Replace_TokenValueHasToken_DoesNotReplaceItAgain()
    {
        // act
        string result = StormXmlTokenReplacer.Replace("##nested##", _tokenValues);

        // assert
        result.Should().Be("##abil##");
    }

    [TestMethod]
    public void Replace_TokenNameDifferentCase_KeepsToken()
    {
        // act
        string result = StormXmlTokenReplacer.Replace("##Abil##", _tokenValues);

        // assert
        result.Should().Be("##Abil##");
    }

    [TestMethod]
    public void Replace_ValuesLongerThanTheBuffer_ReturnsAllOfThem()
    {
        // arrange
        Dictionary<string, string> tokenValues = new(StringComparer.Ordinal) { ["a"] = new string('z', 1000) };
        string value = string.Concat(Enumerable.Repeat("##a##.", 50));

        // act
        string result = StormXmlTokenReplacer.Replace(value, tokenValues);

        // assert
        result.Should().Be(string.Concat(Enumerable.Repeat(new string('z', 1000) + ".", 50)));
    }
}
