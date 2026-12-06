using System.Data;

namespace Heroes.StormData.StormMath.Tests;

[TestClass]
public sealed class StormConstantTests
{
    [TestMethod]
    public void TryGetValue_ConstNotFound_ReturnsFalse()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        // act
        bool result = StormConstant.TryGetValue(layeredDataStorage.Elements, "$NotAConst", out string? value);

        // assert
        result.Should().BeFalse();
        value.Should().BeNull();
    }

    [TestMethod]
    [DataRow("1330")]
    [DataRow("0.30")]
    [DataRow("-12.5")]
    [DataRow("AMFilterWeapon00")]
    public void TryGetValue_ConstIsNotAnExpression_ReturnsValueAsWritten(string constValue)
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddConstElement(layeredDataStorage, StormModType.Base, $"""<const id="$Const" value="{constValue}" />""");

        // act
        bool result = StormConstant.TryGetValue(layeredDataStorage.Elements, "$Const", out string? value);

        // assert
        result.Should().BeTrue();
        value.Should().Be(constValue);
    }

    [TestMethod]
    public void TryGetValue_ConstHasExpressionWithoutEvaluateAsExpression_ReturnsValueAsWritten()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$Damage" value="35" />""");
        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$HalfDamage" value="/($Damage 2)" />""");

        // act
        bool result = StormConstant.TryGetValue(layeredDataStorage.Elements, "$HalfDamage", out string? value);

        // assert
        result.Should().BeTrue();
        value.Should().Be("/($Damage 2)");
    }

    [TestMethod]
    public void TryGetValue_ConstIsAnExpression_ReturnsEvaluatedValue()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$XalatathDarkHeartRitualLinkDamage" value="35" />""");
        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$XalatathDarkHeartRitualSecondaryLinkDamage" value="/($XalatathDarkHeartRitualLinkDamage 2)" evaluateAsExpression="1" />""");

        // act
        bool result = StormConstant.TryGetValue(layeredDataStorage.Elements, "$XalatathDarkHeartRitualSecondaryLinkDamage", out string? value);

        // assert
        result.Should().BeTrue();
        value.Should().Be("17.5");
    }

    [TestMethod]
    public void TryGetValue_ConstIsAnExpression_DoesNotUpdateTheConstElement()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$Damage" value="35" />""");
        StormXmlConstElement constElement = AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$HalfDamage" value="/($Damage 2)" evaluateAsExpression="1" />""");

        // act
        StormConstant.TryGetValue(layeredDataStorage.Elements, "$HalfDamage", out _);

        // assert
        constElement.Value.Should().Be("/($Damage 2)");
        layeredDataStorage.Elements.TryGetFirstStormXmlConstElementById("$HalfDamage", out StormXmlConstElement? cachedConstElement).Should().BeTrue();
        cachedConstElement!.Value.Should().Be("/($Damage 2)");
    }

    [TestMethod]
    public void TryGetValue_ConstRefersToConstAddedAfterIt_ReturnsEvaluatedValue()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$XalatathShadowMarkOuterDamage" value="/($XalatathShadowMarkInnerDamage 2)" evaluateAsExpression="1" />""");
        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$XalatathShadowMarkInnerDamage" value="130" />""");

        // act
        bool result = StormConstant.TryGetValue(layeredDataStorage.Elements, "$XalatathShadowMarkOuterDamage", out string? value);

        // assert
        result.Should().BeTrue();
        value.Should().Be("65");
    }

    [TestMethod]
    public void TryGetValue_ChainOfExpressionConsts_ReturnsEvaluatedValue()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$Third" value="-($Second 25)" evaluateAsExpression="1" />""");
        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$Second" value="*($First 2)" evaluateAsExpression="1" />""");
        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$First" value="50" />""");

        // act
        bool result = StormConstant.TryGetValue(layeredDataStorage.Elements, "$Third", out string? value);

        // assert
        result.Should().BeTrue();
        value.Should().Be("75");
    }

    [TestMethod]
    public void TryGetValue_ExpressionHasNegatedConst_ReturnsEvaluatedValue()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$ArthasArmyOfTheDeadGhoulDecayRate" value="60" />""");
        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$ArthasArmyOfTheDeadGhoulLifeDuration" value="/(1200 -$ArthasArmyOfTheDeadGhoulDecayRate)" evaluateAsExpression="1" />""");

        // act
        bool result = StormConstant.TryGetValue(layeredDataStorage.Elements, "$ArthasArmyOfTheDeadGhoulLifeDuration", out string? value);

        // assert
        result.Should().BeTrue();
        value.Should().Be("-20");
    }

    [TestMethod]
    public void TryGetValue_ExpressionHasConstThatIsNotFound_ConstIsZero()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$Const" value="+($NotAConst 10)" evaluateAsExpression="1" />""");

        // act
        bool result = StormConstant.TryGetValue(layeredDataStorage.Elements, "$Const", out string? value);

        // assert
        result.Should().BeTrue();
        value.Should().Be("10");
    }

    [TestMethod]
    [DataRow("1.1", "33", "0.0332")] // XalatathVoidEruptionV2ExplosionDamageTokenScale, 0.033333 is not a fixed-point step
    [DataRow("0.3", "100", "0.003")] // DiabloBlackSoulstoneMaxHealthPercentageGainPerToken
    [DataRow("1488", "48", "31")] // LucioSoundBarrierShieldPerStack
    [DataRow("200", "6", "33.3333")] // XalatathMarkedResilienceShieldHealthPerStack
    public void TryGetValue_ConstIsAnExpression_ReturnsFixedPointValue(string dividend, string divisor, string expected)
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddConstElement(layeredDataStorage, StormModType.Base, $"""<const id="$Dividend" value="{dividend}" />""");
        AddConstElement(layeredDataStorage, StormModType.Base, $"""<const id="$Divisor" value="{divisor}" />""");
        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$Result" value="/($Dividend $Divisor)" evaluateAsExpression="1" />""");

        // act
        StormConstant.TryGetValue(layeredDataStorage.Elements, "$Result", out string? value);

        // assert
        value.Should().Be(expected);
    }

    // each number is rounded to its nearest step of 1/4096 before the calculation, then the result is rounded down to a step, as checked in game
    [TestMethod]
    [DataRow("-(0.3 1)", "-0.7")] // YrelBasicAbilityChannelPercentageScale, 1229/4096 - 1 is -2867/4096, while -0.7 as written would round down to -0.7002
    [DataRow("*(6.3 2)", "12.6")] // 25805/4096 * 2, while 12.6 as written would round down to 12.5999
    [DataRow("negate(0.3)", "-0.3")] // -1229/4096, an exact step, is not moved to the step below
    [DataRow("/(1.1 33)", "0.0332")] // 4506/4096 / 33 is 136.5 steps, rounded down to 136
    public void TryGetValue_ConstIsAnExpression_RoundsEachNumberToAStepFirst(string expression, string expected)
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddConstElement(layeredDataStorage, StormModType.Base, $"""<const id="$Result" value="{expression}" evaluateAsExpression="1" />""");

        // act
        StormConstant.TryGetValue(layeredDataStorage.Elements, "$Result", out string? value);

        // assert
        value.Should().Be(expected);
    }

    [TestMethod]
    public void TryGetValue_ExpressionRefersToAnExpressionConst_UsesItsStoredValue()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$AbathurLocustHealth" value="225" />""");
        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$AbathurLocustDecayDuration" value="17" />""");
        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$AbathurLocustLifeDecayRate" value="/($AbathurLocustHealth $AbathurLocustDecayDuration)" evaluateAsExpression="1" />""");
        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$AbathurLocustBombardDecayModifier" value="0.6" />""");
        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$AbathurLocustBombardLifeDecayRate" value="*($AbathurLocustLifeDecayRate $AbathurLocustBombardDecayModifier)" evaluateAsExpression="1" />""");

        // act
        StormConstant.TryGetValue(layeredDataStorage.Elements, "$AbathurLocustBombardLifeDecayRate", out string? value);

        // assert
        // 225/17 is stored as 54211/4096 (13.2349), then * 2458/4096 (0.6) is 32531.89 steps, rounded down to 32531.
        // With 225/17 not stored as a step first, it would be 7.9424
        value.Should().Be("7.9421");
    }

    [TestMethod]
    public void TryGetValue_ConstIsInMoreThanOneLayer_ReturnsValueOfFirstLayer()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$Damage" value="100" />""");
        AddConstElement(layeredDataStorage, StormModType.Map, """<const id="$Damage" value="200" />""");
        AddConstElement(layeredDataStorage, StormModType.Custom, """<const id="$Damage" value="300" />""");

        // act
        StormConstant.TryGetValue(layeredDataStorage.Elements, "$Damage", out string? value);

        // assert
        value.Should().Be("300");
    }

    [TestMethod]
    public void TryGetValue_ExpressionRefersToConstChangedInLaterLayer_UsesConstOfLaterLayer()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$Damage" value="100" />""");
        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$HalfDamage" value="/($Damage 2)" evaluateAsExpression="1" />""");
        AddConstElement(layeredDataStorage, StormModType.Map, """<const id="$Damage" value="200" />""");

        // act
        StormConstant.TryGetValue(layeredDataStorage.Elements, "$HalfDamage", out string? value);

        // assert
        value.Should().Be("100");
    }

    [TestMethod]
    [DataRow("")]
    [DataRow(" ")]
    public void TryGetValue_ExpressionIsEmpty_ReturnsValueAsWritten(string constValue)
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddConstElement(layeredDataStorage, StormModType.Base, $"""<const id="$Const" value="{constValue}" evaluateAsExpression="1" />""");

        // act
        bool result = StormConstant.TryGetValue(layeredDataStorage.Elements, "$Const", out string? value);

        // assert
        result.Should().BeTrue();
        value.Should().Be(constValue);
    }

    [TestMethod]
    public void TryGetValue_ExpressionIsNotValid_ThrowsSyntaxErrorException()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$Const" value="+(1)" evaluateAsExpression="1" />""");

        // act
        Action act = () => StormConstant.TryGetValue(layeredDataStorage.Elements, "$Const", out _);

        // assert
        act.Should().Throw<SyntaxErrorException>();
    }

    [TestMethod]
    public void TryGetValue_ConstRefersToItself_ReturnsNumber()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$Self" value="+($Self 1)" evaluateAsExpression="1" />""");

        // act
        bool result = StormConstant.TryGetValue(layeredDataStorage.Elements, "$Self", out string? value);

        // assert
        result.Should().BeTrue();
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out _).Should().BeTrue();
    }

    [TestMethod]
    public void TryGetValue_ConstsReferToEachOther_ReturnsNumber()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$First" value="+($Second 1)" evaluateAsExpression="1" />""");
        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$Second" value="+($First 1)" evaluateAsExpression="1" />""");

        // act
        bool result = StormConstant.TryGetValue(layeredDataStorage.Elements, "$First", out string? value);

        // assert
        result.Should().BeTrue();
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out _).Should().BeTrue();
    }

    [TestMethod]
    public void TryGetValue_AfterConstThatRefersToItself_EvaluatesOtherConsts()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$Self" value="+($Self 1)" evaluateAsExpression="1" />""");
        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$Third" value="-($Second 25)" evaluateAsExpression="1" />""");
        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$Second" value="*($First 2)" evaluateAsExpression="1" />""");
        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$First" value="50" />""");

        StormConstant.TryGetValue(layeredDataStorage.Elements, "$Self", out _);

        // act
        StormConstant.TryGetValue(layeredDataStorage.Elements, "$Third", out string? value);

        // assert
        value.Should().Be("75");
    }

    [TestMethod]
    public void TryGetValue_MultiThreading_ReturnsValues()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$Self" value="+($Self 1)" evaluateAsExpression="1" />""");
        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$Third" value="-($Second 25)" evaluateAsExpression="1" />""");
        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$Second" value="*($First 2)" evaluateAsExpression="1" />""");
        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$First" value="50" />""");

        string[] values = new string[1000];

        // act
        Parallel.For(0, values.Length, i =>
        {
            // a const that refers to itself, on the same threads, doesn't affect the other evaluations
            if (i % 2 == 0)
                StormConstant.TryGetValue(layeredDataStorage.Elements, "$Self", out _);

            StormConstant.TryGetValue(layeredDataStorage.Elements, "$Third", out string? value);
            values[i] = value!;
        });

        // assert
        values.Should().AllBe("75");
    }

    [TestMethod]
    public void GetValue_ConstIsAnExpression_ReturnsEvaluatedValue()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        AddConstElement(layeredDataStorage, StormModType.Base, """<const id="$TyraelElDruinsMightSlowAmountPos" value="0.3" />""");

        // not in the data storage, its consts are
        StormXmlConstElement constElement = XmlReaderHelper.GetStormXmlConstElement("""<const id="$TyraelElDruinsMightSlowAmount" value="negate($TyraelElDruinsMightSlowAmountPos)" evaluateAsExpression="1" />""");

        // act
        string value = StormConstant.GetValue(layeredDataStorage.Elements, constElement);

        // assert
        value.Should().Be("-0.3");
        constElement.Value.Should().Be("negate($TyraelElDruinsMightSlowAmountPos)");
    }

    [TestMethod]
    public void GetValue_ConstIsNotAnExpression_ReturnsValueAsWritten()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = new();

        StormXmlConstElement constElement = XmlReaderHelper.GetStormXmlConstElement("""<const id="$Const" value="AMFilterWeapon00" />""");

        // act
        string value = StormConstant.GetValue(layeredDataStorage.Elements, constElement);

        // assert
        value.Should().Be("AMFilterWeapon00");
    }

    private static StormXmlConstElement AddConstElement(LayeredDataStorage layeredDataStorage, StormModType stormModType, string xml)
    {
        StormXmlConstElement constElement = XmlReaderHelper.GetStormXmlConstElement(xml);

        layeredDataStorage.GetDataStorage(stormModType).AddConstElement(constElement);

        return constElement;
    }
}
