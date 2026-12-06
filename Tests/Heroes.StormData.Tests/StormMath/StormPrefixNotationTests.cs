using System.Collections.Concurrent;
using System.Data;

namespace Heroes.StormData.StormMath.Tests;

[TestClass]
public sealed class StormPrefixNotationTests
{
    // each number is first rounded to its nearest step of 1/4096, e.g. 0.1 is 410/4096 (0.10009765625), as the game calculates with those
    [TestMethod]
    [DataRow(4, "4")]
    [DataRow(0, "d")]
    [DataRow(0, "*")]
    [DataRow(-90, "negate(90)")]
    [DataRow(1, "/(4 4)")]
    [DataRow(0, "/(0 4)")]
    [DataRow(4, "/(4 0)")]
    [DataRow(0.01251220703125, "/(*(0.1 0.5) 4)")] // 410/4096 * 0.5 / 4
    [DataRow(2.125, "/(*(+(-(10.23 0.23) 7) 0.5) 4)")]
    [DataRow(79191.225, "/(*(+(-(-(1000.5675 234.12345) 0.232) 7.14) 0.5) 0.005)")] // 0.005 is 20/4096 (0.0048828125)
    [DataRow(-1, "/(negate(4) 4)")]
    [DataRow(-0.1251220703125, "/(*(0.1 negate(5)) 4)")]
    [DataRow(-0.01251220703125, "/(*(0.1 negate(0.5)) 4)")]
    [DataRow(200, "+(1000 negate(800))")]
    [DataRow(0.006251017252604167, "/(0.3 *(3 16))")] // 1229/4096 / 48
    [DataRow(82.5, "+(-(100 60) *(5 8.5))")]
    [DataRow(60, "max(-(80 20) 0)")]
    [DataRow(25, "min(+(80 20) 25)")]
    [DataRow(5, "round(5.172)")]
    [DataRow(5, "round(/(150 29))")]
    [DataRow(6, "round(5.5)")]
    [DataRow(4, "round(4.499)")]
    [DataRow(5, "floor(5.172)")]
    [DataRow(5, "floor(5.99)")]
    [DataRow(48, "floor(/(6 0.125))")]
    [DataRow(5, "floor(/(150 29))")]
    [DataRow(-6, "floor(-5.5)")]
    [DataRow(-5, "negate(floor(5.5))")]
    [DataRow(31, "/(1488 floor(/(6 0.125)))")]
    [DataRow(2, "floor(/(0.3 0.1))")] // 1229/410 is 2.9976
    [DataRow(-3, "floor(/(negate(0.3) 0.1))")]
    [DataRow(1, "round(/(0.15 0.1))")] // 614/410 is 1.4976
    [DataRow(1, "floor(*(/(1 49) 49))")] // 0.9999999999999999 as a double
    [DataRow(5, "-negate(5)")]
    [DataRow(-6, "-round(5.5)")]
    [DataRow(5, "+(-floor(5.5) 10)")]
    [DataRow(0, "-")]
    public void Compute_ValidNumberExpressions_ReturnsValue(double expected, string expression)
    {
        // arrange
        // act
        double result = StormPrefixNotation.Compute(null!, expression);

        // assert
        result.Should().Be(expected);
    }

    [TestMethod]
    public void Compute_AllMultiThreading_ReturnsValues()
    {
        // arrange
        List<string> expressions = [];
        ConcurrentBag<double> results = [];

        for (int i = 0; i < 100; i++)
        {
            expressions.Add("/(*(+(-(10.23 0.23) 7) 0.5) 4)");
        }

        // act
        Parallel.ForEach(expressions, (x) =>
        {
            results.Add(StormPrefixNotation.Compute(null!, x));
        });

        // assert
        results.Should().AllBeEquivalentTo(2.125);
    }

    [TestMethod]
    public void Compute_InvalidExpression_ThrowException()
    {
        // arrange
        string expression = "*(1(*a4/z)+0*100";

        // act
        Action act = () => StormPrefixNotation.Compute(null!, expression);

        // assert
        act.Should().Throw<SyntaxErrorException>();
    }

    [TestMethod]
    public void Compute_WithConstantInExpression_ReturnsValue()
    {
        // arrange
        string expression = "-(/(0.75 $GazloweDethLazorLeechAmount) 1)";

        LayeredDataStorage layeredDataStorage = new();
        DataStorage dataStorage = layeredDataStorage.GetDataStorage(StormModType.Base);

        dataStorage.AddConstElement(XmlReaderHelper.GetStormXmlConstElement(
            """
            <const id="$GazloweDethLazorLeechAmount" value="0.25" />
            """));

        // act
        double result = StormPrefixNotation.Compute(layeredDataStorage.Elements, expression);

        // assert
        result.Should().Be(2);
    }

    [TestMethod]
    public void Compute_WithConstantNotFound_ReturnsValue()
    {
        // arrange
        string expression = "-(/(0.75 $DoesNotExist) 1)";

        LayeredDataStorage layeredDataStorage = new();
        DataStorage dataStorage = layeredDataStorage.GetDataStorage(StormModType.Base);

        dataStorage.AddConstElement(XmlReaderHelper.GetStormXmlConstElement(
            """
            <const id="$GazloweDethLazorLeechAmount" value="0.25" />
            """));

        // act
        double result = StormPrefixNotation.Compute(layeredDataStorage.Elements, expression);

        // assert
        result.Should().Be(-0.25);
    }

    [TestMethod]
    public void Compute_WithANegateConstantExpression_ReturnsValue()
    {
        // arrange
        string expression = "negate($AlexstraszaFlameBuffetSlowAmountPos)";

        LayeredDataStorage layeredDataStorage = new();
        DataStorage dataStorage = layeredDataStorage.GetDataStorage(StormModType.Base);

        dataStorage.AddConstElement(XmlReaderHelper.GetStormXmlConstElement(
            """
            <const id="$AlexstraszaFlameBuffetSlowAmountPos" value="0.4" />
            """));

        // act
        double result = StormPrefixNotation.Compute(layeredDataStorage.Elements, expression);

        // assert
        result.Should().Be(-0.39990234375); // 0.4 is 1638/4096
    }

    [TestMethod]
    public void Compute_WithAConstantInANegateExpression_ReturnsValue()
    {
        // arrange
        string expression = "negate(+($AlexstraszaFlameBuffetSlowAmountPos $AlexstraszaFlameBuffetHeatExhaustionBonusSlowAmount))";

        LayeredDataStorage layeredDataStorage = new();
        DataStorage dataStorage = layeredDataStorage.GetDataStorage(StormModType.Base);

        dataStorage.AddConstElement(XmlReaderHelper.GetStormXmlConstElement(
            """
            <const id="$AlexstraszaFlameBuffetSlowAmountPos" value="0.4" />
            """));

        dataStorage.AddConstElement(XmlReaderHelper.GetStormXmlConstElement(
            """
            <const id="$AlexstraszaFlameBuffetHeatExhaustionBonusSlowAmount" value="0.1" />
            """));

        // act
        double result = StormPrefixNotation.Compute(layeredDataStorage.Elements, expression);

        // assert
        result.Should().Be(-0.5);
    }

    [TestMethod]
    [DataRow("5", "-$ThrallEchooftheElementsStackLossOnDeath", -5)]
    [DataRow("-10", "-$ThrallEchooftheElementsStackLossOnDeath", 10)]
    [DataRow("0.35", "-$ThrallEchooftheElementsStackLossOnDeath", -0.35009765625)] // 1434/4096
    [DataRow("60", "/(1200 -$ThrallEchooftheElementsStackLossOnDeath)", -20)]
    [DataRow("60", "-$DoesNotExist", 0)]
    public void Compute_WithANegatedConstant_ReturnsValue(string constValue, string expression, double expected)
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();
        DataStorage dataStorage = layeredDataStorage.GetDataStorage(StormModType.Base);

        dataStorage.AddConstElement(XmlReaderHelper.GetStormXmlConstElement(
            $"""
            <const id="$ThrallEchooftheElementsStackLossOnDeath" value="{constValue}" />
            """));

        // act
        double result = StormPrefixNotation.Compute(layeredDataStorage.Elements, expression);

        // assert
        result.Should().Be(expected);
    }

    [TestMethod]
    public void Compute_WithConstantsInAFloorExpression_ReturnsValue()
    {
        // arrange
        string expression = "floor(/($LucioSoundBarrierDecayDuration $LucioSoundBarrierDecayPeriod))";

        LayeredDataStorage layeredDataStorage = new();
        DataStorage dataStorage = layeredDataStorage.GetDataStorage(StormModType.Base);

        dataStorage.AddConstElement(XmlReaderHelper.GetStormXmlConstElement(
            """
            <const id="$LucioSoundBarrierDecayDuration" value="6" />
            """));

        dataStorage.AddConstElement(XmlReaderHelper.GetStormXmlConstElement(
            """
            <const id="$LucioSoundBarrierDecayPeriod" value="0.125" />
            """));

        // act
        double result = StormPrefixNotation.Compute(layeredDataStorage.Elements, expression);

        // assert
        result.Should().Be(48);
    }
}