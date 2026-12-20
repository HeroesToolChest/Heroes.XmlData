namespace Heroes.StormData.StormMath.Tests;

/// <summary>
/// Checks the value-at-a-level calculation (see <see cref="LevelScalingReference"/>) against values read in game.
/// </summary>
/// <remarks>
/// All readings were taken in game on builds 98785 and 98858, from 2026-12-05 to 2026-12-18. They are all in the Data\ingame-scale-checks.xlsx workbook
/// (sheets Ability tooltips, Scaled value checks, Hero life &amp; regen, Negative regen checks, Weapon &amp; shield checks, Damage per level checks).
/// </remarks>
[TestClass]
public sealed class InGameLevelScalingTests
{
    // Tooltips: the formula and precision are what Heroes.StormData writes in the tooltip's level expression (as in its gamestrings for build 98858).
    // Each scaled() is worked out at the level, then the formula in doubles, then rounded to the precision, halves to even.
    // Readings are from the Ability tooltips and Scaled value checks sheets.
    [TestMethod]
    [DataRow("scaled(5000,0.0400390625)", 0, 1, 5200d, DisplayName = "Ragnaros Molten Core health, level 1")]
    [DataRow("scaled(5000,0.0400390625)", 0, 5, 6084d, DisplayName = "Ragnaros Molten Core health, level 5")]
    [DataRow("scaled(5000,0.0400390625)", 0, 10, 7404d, DisplayName = "Ragnaros Molten Core health, level 10")]
    [DataRow("scaled(5000,0.0400390625)", 0, 15, 9010d, DisplayName = "Ragnaros Molten Core health, level 15")]
    [DataRow("scaled(5000,0.0400390625)", 0, 20, 10964d, DisplayName = "Ragnaros Molten Core health, level 20")]
    [DataRow("scaled(5000,0.0400390625)", 0, 25, 13342d, DisplayName = "Ragnaros Molten Core health, level 25")]
    [DataRow("scaled(5000,0.0400390625)", 0, 30, 16235d, DisplayName = "Ragnaros Molten Core health, level 30")]
    [DataRow("scaled(1000,0.0400390625)", 0, 1, 1040d, DisplayName = "Muradin Avatar health, level 1")]
    [DataRow("scaled(1000,0.0400390625)", 0, 5, 1217d, DisplayName = "Muradin Avatar health, level 5")]
    [DataRow("scaled(1000,0.0400390625)", 0, 10, 1481d, DisplayName = "Muradin Avatar health, level 10")]
    [DataRow("scaled(1000,0.0400390625)", 0, 15, 1802d, DisplayName = "Muradin Avatar health, level 15")]
    [DataRow("scaled(1000,0.0400390625)", 0, 20, 2193d, DisplayName = "Muradin Avatar health, level 20")]
    [DataRow("scaled(1000,0.0400390625)", 0, 25, 2668d, DisplayName = "Muradin Avatar health, level 25")]
    [DataRow("scaled(1000,0.0400390625)", 0, 30, 3247d, DisplayName = "Muradin Avatar health, level 30")]
    [DataRow("scaled(31,0.0400390625)*48", 0, 1, 1548d, DisplayName = "Lúcio Sound Barrier shield, level 1")] // 1547.58
    [DataRow("scaled(31,0.0400390625)*48", 0, 5, 1811d, DisplayName = "Lúcio Sound Barrier shield, level 5")]
    [DataRow("scaled(31,0.0400390625)*48", 0, 10, 2203d, DisplayName = "Lúcio Sound Barrier shield, level 10")]
    [DataRow("scaled(31,0.0400390625)*48", 0, 15, 2681d, DisplayName = "Lúcio Sound Barrier shield, level 15")]
    [DataRow("scaled(31,0.0400390625)*48", 0, 16, 2789d, DisplayName = "Lúcio Sound Barrier shield, level 16")]
    [DataRow("scaled(31,0.0400390625)*48", 0, 20, 3263d, DisplayName = "Lúcio Sound Barrier shield, level 20")]
    [DataRow("scaled(31,0.0400390625)*48", 0, 25, 3970d, DisplayName = "Lúcio Sound Barrier shield, level 25")]
    [DataRow("scaled(31,0.0400390625)*48", 0, 28, 4467d, DisplayName = "Lúcio Sound Barrier shield, level 28")]
    [DataRow("scaled(31,0.0400390625)*48", 0, 30, 4831d, DisplayName = "Lúcio Sound Barrier shield, level 30")]
    [DataRow("scaled(1100,0.0400390625)", 0, 1, 1144d, DisplayName = "D.Va Self-Destruct max damage, level 1")]
    [DataRow("scaled(1100,0.0400390625)", 0, 5, 1339d, DisplayName = "D.Va Self-Destruct max damage, level 5")]
    [DataRow("scaled(1100,0.0400390625)", 0, 10, 1629d, DisplayName = "D.Va Self-Destruct max damage, level 10")]
    [DataRow("scaled(1100,0.0400390625)", 0, 15, 1982d, DisplayName = "D.Va Self-Destruct max damage, level 15")]
    [DataRow("scaled(1100,0.0400390625)", 0, 20, 2412d, DisplayName = "D.Va Self-Destruct max damage, level 20")]
    [DataRow("scaled(1100,0.0400390625)", 0, 25, 2935d, DisplayName = "D.Va Self-Destruct max damage, level 25")]
    [DataRow("scaled(1100,0.0400390625)", 0, 30, 3572d, DisplayName = "D.Va Self-Destruct max damage, level 30")]
    [DataRow("scaled(475,0.047607421875)", 0, 1, 498d, DisplayName = "Falstad Hinterland Blast, level 1")]
    [DataRow("scaled(475,0.047607421875)", 0, 5, 599d, DisplayName = "Falstad Hinterland Blast, level 5")]
    [DataRow("scaled(475,0.047607421875)", 0, 10, 756d, DisplayName = "Falstad Hinterland Blast, level 10")]
    [DataRow("scaled(475,0.047607421875)", 0, 15, 954d, DisplayName = "Falstad Hinterland Blast, level 15")]
    [DataRow("scaled(475,0.047607421875)", 0, 20, 1204d, DisplayName = "Falstad Hinterland Blast, level 20")]
    [DataRow("scaled(475,0.047607421875)", 0, 25, 1519d, DisplayName = "Falstad Hinterland Blast, level 25")]
    [DataRow("scaled(475,0.047607421875)", 0, 30, 1917d, DisplayName = "Falstad Hinterland Blast, level 30")]
    [DataRow("scaled(34,0.044921875)*6", 0, 1, 213d, DisplayName = "Gul'dan Corruption, level 1")]
    [DataRow("scaled(34,0.044921875)*6", 0, 5, 254d, DisplayName = "Gul'dan Corruption, level 5")]
    [DataRow("scaled(34,0.044921875)*6", 0, 10, 317d, DisplayName = "Gul'dan Corruption, level 10")]
    [DataRow("scaled(34,0.044921875)*6", 0, 15, 394d, DisplayName = "Gul'dan Corruption, level 15")]
    [DataRow("scaled(34,0.044921875)*6", 0, 20, 491d, DisplayName = "Gul'dan Corruption, level 20")]
    [DataRow("scaled(34,0.044921875)*6", 0, 25, 612d, DisplayName = "Gul'dan Corruption, level 25")] // 611.94
    [DataRow("scaled(34,0.044921875)*6", 0, 30, 762d, DisplayName = "Gul'dan Corruption, level 30")]
    [DataRow("scaled(320,0.02490234375)", 0, 1, 328d, DisplayName = "Kel'Thuzad Shadow Fissure, level 1")]
    [DataRow("scaled(320,0.02490234375)", 0, 5, 362d, DisplayName = "Kel'Thuzad Shadow Fissure, level 5")]
    [DataRow("scaled(320,0.02490234375)", 0, 10, 409d, DisplayName = "Kel'Thuzad Shadow Fissure, level 10")]
    [DataRow("scaled(320,0.02490234375)", 0, 15, 463d, DisplayName = "Kel'Thuzad Shadow Fissure, level 15")]
    [DataRow("scaled(320,0.02490234375)", 0, 20, 523d, DisplayName = "Kel'Thuzad Shadow Fissure, level 20")]
    [DataRow("scaled(320,0.02490234375)", 0, 25, 592d, DisplayName = "Kel'Thuzad Shadow Fissure, level 25")]
    [DataRow("scaled(320,0.02490234375)", 0, 30, 669d, DisplayName = "Kel'Thuzad Shadow Fissure, level 30")]
    [DataRow("scaled(137,0.0400390625)*100", 0, 1, 14249d, DisplayName = "Murky ...And a Shark Too! %, level 1")] // 14248.54
    [DataRow("scaled(137,0.0400390625)*100", 0, 5, 16671d, DisplayName = "Murky ...And a Shark Too! %, level 5")]
    [DataRow("scaled(137,0.0400390625)*100", 0, 10, 20287d, DisplayName = "Murky ...And a Shark Too! %, level 10")]
    [DataRow("scaled(137,0.0400390625)*100", 0, 15, 24687d, DisplayName = "Murky ...And a Shark Too! %, level 15")]
    [DataRow("scaled(137,0.0400390625)*100", 0, 20, 30041d, DisplayName = "Murky ...And a Shark Too! %, level 20")]
    [DataRow("scaled(137,0.0400390625)*100", 0, 21, 31243d, DisplayName = "Murky ...And a Shark Too! %, level 21")]
    [DataRow("scaled(137,0.0400390625)*100", 0, 22, 32494d, DisplayName = "Murky ...And a Shark Too! %, level 22")]
    [DataRow("scaled(137,0.0400390625)*100", 0, 23, 33795d, DisplayName = "Murky ...And a Shark Too! %, level 23")]
    [DataRow("scaled(137,0.0400390625)*100", 0, 24, 35149d, DisplayName = "Murky ...And a Shark Too! %, level 24")]
    [DataRow("scaled(137,0.0400390625)*100", 0, 25, 36556d, DisplayName = "Murky ...And a Shark Too! %, level 25")]
    [DataRow("scaled(137,0.0400390625)*100", 0, 26, 38020d, DisplayName = "Murky ...And a Shark Too! %, level 26")]
    [DataRow("scaled(137,0.0400390625)*100", 0, 30, 44484d, DisplayName = "Murky ...And a Shark Too! %, level 30")]
    [DataRow("scaled(320,0.0400390625)+(scaled(320,0.0400390625)*(0.0332*33))", 0, 0, 671d, DisplayName = "Xal'atath Void Eruption explosion, base value (Hero Collection)")]
    [DataRow("scaled(320,0.0400390625)+(scaled(320,0.0400390625)*(0.0332*33))", 0, 1, 697d, DisplayName = "Xal'atath Void Eruption explosion, level 1")]
    [DataRow("scaled(320,0.0400390625)+(scaled(320,0.0400390625)*(0.0332*33))", 0, 5, 816d, DisplayName = "Xal'atath Void Eruption explosion, level 5")]
    [DataRow("scaled(320,0.0400390625)+(scaled(320,0.0400390625)*(0.0332*33))", 0, 10, 993d, DisplayName = "Xal'atath Void Eruption explosion, level 10")]
    [DataRow("scaled(320,0.0400390625)+(scaled(320,0.0400390625)*(0.0332*33))", 0, 15, 1208d, DisplayName = "Xal'atath Void Eruption explosion, level 15")]
    [DataRow("scaled(320,0.0400390625)+(scaled(320,0.0400390625)*(0.0332*33))", 0, 20, 1470d, DisplayName = "Xal'atath Void Eruption explosion, level 20")]
    [DataRow("scaled(320,0.0400390625)+(scaled(320,0.0400390625)*(0.0332*33))", 0, 22, 1591d, DisplayName = "Xal'atath Void Eruption explosion, level 22")]
    [DataRow("scaled(320,0.0400390625)+(scaled(320,0.0400390625)*(0.0332*33))", 0, 24, 1720d, DisplayName = "Xal'atath Void Eruption explosion, level 24")]
    [DataRow("scaled(320,0.0400390625)+(scaled(320,0.0400390625)*(0.0332*33))", 0, 25, 1789d, DisplayName = "Xal'atath Void Eruption explosion, level 25")]
    [DataRow("scaled(320,0.0400390625)+(scaled(320,0.0400390625)*(0.0332*33))", 0, 27, 1936d, DisplayName = "Xal'atath Void Eruption explosion, level 27")]
    [DataRow("scaled(320,0.0400390625)+(scaled(320,0.0400390625)*(0.0332*33))", 0, 29, 2094d, DisplayName = "Xal'atath Void Eruption explosion, level 29")]
    [DataRow("scaled(320,0.0400390625)+(scaled(320,0.0400390625)*(0.0332*33))", 0, 30, 2177d, DisplayName = "Xal'atath Void Eruption explosion, level 30")]
    [DataRow("scaled(140,0.0400390625)*(1+(-0.7))", 0, 1, 44d, DisplayName = "Yrel Righteous Hammer uncharged, level 1")]
    [DataRow("scaled(140,0.0400390625)*(1+(-0.7))", 0, 5, 51d, DisplayName = "Yrel Righteous Hammer uncharged, level 5")]
    [DataRow("scaled(140,0.0400390625)*(1+(-0.7))", 0, 8, 57d, DisplayName = "Yrel Righteous Hammer uncharged, level 8")]
    [DataRow("scaled(140,0.0400390625)*(1+(-0.7))", 0, 10, 62d, DisplayName = "Yrel Righteous Hammer uncharged, level 10")]
    [DataRow("scaled(140,0.0400390625)*(1+(-0.7))", 0, 15, 76d, DisplayName = "Yrel Righteous Hammer uncharged, level 15")]
    [DataRow("scaled(140,0.0400390625)*(1+(-0.7))", 0, 19, 89d, DisplayName = "Yrel Righteous Hammer uncharged, level 19")]
    [DataRow("scaled(140,0.0400390625)*(1+(-0.7))", 0, 20, 92d, DisplayName = "Yrel Righteous Hammer uncharged, level 20")]
    [DataRow("scaled(140,0.0400390625)*(1+(-0.7))", 0, 22, 100d, DisplayName = "Yrel Righteous Hammer uncharged, level 22")]
    [DataRow("scaled(140,0.0400390625)*(1+(-0.7))", 0, 24, 108d, DisplayName = "Yrel Righteous Hammer uncharged, level 24")]
    [DataRow("scaled(140,0.0400390625)*(1+(-0.7))", 0, 25, 112d, DisplayName = "Yrel Righteous Hammer uncharged, level 25")]
    [DataRow("scaled(140,0.0400390625)*(1+(-0.7))", 0, 30, 136d, DisplayName = "Yrel Righteous Hammer uncharged, level 30")]
    [DataRow("scaled(160,0.0400390625)*(1+(-0.7))", 0, 1, 50d, DisplayName = "Yrel Vindication uncharged, level 1")]
    [DataRow("scaled(160,0.0400390625)*(1+(-0.7))", 0, 5, 58d, DisplayName = "Yrel Vindication uncharged, level 5")]
    [DataRow("scaled(160,0.0400390625)*(1+(-0.7))", 0, 10, 71d, DisplayName = "Yrel Vindication uncharged, level 10")]
    [DataRow("scaled(160,0.0400390625)*(1+(-0.7))", 0, 15, 86d, DisplayName = "Yrel Vindication uncharged, level 15")] // 86.49
    [DataRow("scaled(160,0.0400390625)*(1+(-0.7))", 0, 17, 94d, DisplayName = "Yrel Vindication uncharged, level 17")]
    [DataRow("scaled(160,0.0400390625)*(1+(-0.7))", 0, 18, 97d, DisplayName = "Yrel Vindication uncharged, level 18")]
    [DataRow("scaled(160,0.0400390625)*(1+(-0.7))", 0, 20, 105d, DisplayName = "Yrel Vindication uncharged, level 20")]
    [DataRow("scaled(160,0.0400390625)*(1+(-0.7))", 0, 25, 128d, DisplayName = "Yrel Vindication uncharged, level 25")]
    [DataRow("scaled(160,0.0400390625)*(1+(-0.7))", 0, 30, 156d, DisplayName = "Yrel Vindication uncharged, level 30")] // 155.86
    public void TooltipValue_InGameReading_MatchesTheGame(string formula, int precision, int level, double shown)
    {
        // act
        double value = LevelScalingReference.TooltipValue(formula, precision, level);

        // assert
        value.Should().Be(shown);
    }

    // Tooltip formulas: Heroes.StormData still writes the formulas the tooltip readings above were checked against.
    // The scalings are as written in the data; the terms and expression have the shape of the tooltip's data reference. The formulas for Lúcio, D.Va, Muradin, Murky
    // and Xal'atath are also checked from the data reference in GameStringParserTests.
    [TestMethod]
    [DataRow(5000d, 0.04, "#", null, "scaled(5000,0.0400390625)", DisplayName = "Ragnaros Molten Core health")]
    [DataRow(1000d, 0.04, "#", null, "scaled(1000,0.0400390625)", DisplayName = "Muradin Avatar health")]
    [DataRow(31d, 0.04, "#*#", new double[] { 48 }, "scaled(31,0.0400390625)*48", DisplayName = "Lúcio Sound Barrier shield")]
    [DataRow(1100d, 0.04, "#", null, "scaled(1100,0.0400390625)", DisplayName = "D.Va Self-Destruct max damage")]
    [DataRow(475d, 0.0475, "#", null, "scaled(475,0.047607421875)", DisplayName = "Falstad Hinterland Blast")]
    [DataRow(34d, 0.045, "#*#", new double[] { 6 }, "scaled(34,0.044921875)*6", DisplayName = "Gul'dan Corruption")]
    [DataRow(320d, 0.025, "#", null, "scaled(320,0.02490234375)", DisplayName = "Kel'Thuzad Shadow Fissure")]
    [DataRow(137d, 0.04, "#*#", new double[] { 100 }, "scaled(137,0.0400390625)*100", DisplayName = "Murky ...And a Shark Too! %")]
    [DataRow(320d, 0.04, "#+(#*(#*#))", new double[] { 0.0332, 33 }, "scaled(320,0.0400390625)+(scaled(320,0.0400390625)*(0.0332*33))", DisplayName = "Xal'atath Void Eruption explosion")]
    [DataRow(140d, 0.04, "#*(1+#)", new double[] { -0.7 }, "scaled(140,0.0400390625)*(1+(-0.7))", DisplayName = "Yrel Righteous Hammer uncharged")]
    [DataRow(160d, 0.04, "#*(1+#)", new double[] { -0.7 }, "scaled(160,0.0400390625)*(1+(-0.7))", DisplayName = "Yrel Vindication uncharged")]
    public void ComputeFormula_InGameReadingTooltip_WritesTheCheckedFormula(double baseValue, double scaling, string expression, double[]? numbers, string expectedFormula)
    {
        // arrange
        // the expression's placeholders are the scaled value (for every # before the first number), then the numbers
        int scaledCount = expression.Count(x => x == StormCalculator.ValuePlaceholder) - (numbers?.Length ?? 0);

        StormFormulaTerm[] terms =
        [
            .. Enumerable.Repeat(StormFormulaTerm.FromScaledNumber(baseValue, scaling), scaledCount),
            .. (numbers ?? []).Select(StormFormulaTerm.FromNumber),
        ];

        // act
        StormFormulaTerm result = StormCalculator.ComputeFormula(expression, terms);

        // assert
        StormFormulaTerm.GetFormula(result.Text).Should().Be(expectedFormula);
    }

    // Hero life: the scaled LifeMax, shown rounded up. Readings are from the Hero life & regen sheet.
    [TestMethod]
    [DataRow(2154d, 0.045, 1, 2251d, DisplayName = "The Butcher, level 1")]
    [DataRow(2154d, 0.045, 5, 2684d, DisplayName = "The Butcher, level 5")]
    [DataRow(2154d, 0.045, 10, 3343d, DisplayName = "The Butcher, level 10")]
    [DataRow(2154d, 0.045, 15, 4164d, DisplayName = "The Butcher, level 15")]
    [DataRow(2154d, 0.045, 20, 5188d, DisplayName = "The Butcher, level 20")]
    [DataRow(2154d, 0.045, 25, 6462d, DisplayName = "The Butcher, level 25")]
    [DataRow(2154d, 0.045, 30, 8050d, DisplayName = "The Butcher, level 30")]
    [DataRow(2950d, 0.045, 1, 3083d, DisplayName = "Cho, level 1")]
    [DataRow(2950d, 0.045, 5, 3675d, DisplayName = "Cho, level 5")]
    [DataRow(2950d, 0.045, 10, 4578d, DisplayName = "Cho, level 10")]
    [DataRow(2950d, 0.045, 15, 5703d, DisplayName = "Cho, level 15")]
    [DataRow(2950d, 0.045, 20, 7104d, DisplayName = "Cho, level 20")]
    [DataRow(2950d, 0.045, 25, 8850d, DisplayName = "Cho, level 25")] // 8849.47
    [DataRow(2950d, 0.045, 30, 11024d, DisplayName = "Cho, level 30")]
    [DataRow(2750d, 0.04, 1, 2861d, DisplayName = "Arthas, level 1")]
    [DataRow(2750d, 0.04, 5, 3347d, DisplayName = "Arthas, level 5")]
    [DataRow(2750d, 0.04, 10, 4073d, DisplayName = "Arthas, level 10")]
    [DataRow(2750d, 0.04, 15, 4956d, DisplayName = "Arthas, level 15")]
    [DataRow(2750d, 0.04, 20, 6031d, DisplayName = "Arthas, level 20")]
    [DataRow(2750d, 0.04, 25, 7338d, DisplayName = "Arthas, level 25")]
    [DataRow(2750d, 0.04, 30, 8930d, DisplayName = "Arthas, level 30")]
    [DataRow(2765d, 0.04, 1, 2876d, DisplayName = "Muradin, level 1")]
    [DataRow(2765d, 0.04, 5, 3365d, DisplayName = "Muradin, level 5")]
    [DataRow(2765d, 0.04, 10, 4095d, DisplayName = "Muradin, level 10")]
    [DataRow(2765d, 0.04, 15, 4983d, DisplayName = "Muradin, level 15")]
    [DataRow(2765d, 0.04, 20, 6064d, DisplayName = "Muradin, level 20")]
    [DataRow(2765d, 0.04, 25, 7378d, DisplayName = "Muradin, level 25")]
    [DataRow(2765d, 0.04, 30, 8979d, DisplayName = "Muradin, level 30")]
    [DataRow(1780d, 0.04, 1, 1852d, DisplayName = "Alexstrasza, level 1")]
    [DataRow(1780d, 0.04, 5, 2167d, DisplayName = "Alexstrasza, level 5")] // 2166.05
    [DataRow(1780d, 0.04, 10, 2636d, DisplayName = "Alexstrasza, level 10")]
    [DataRow(1780d, 0.04, 15, 3208d, DisplayName = "Alexstrasza, level 15")]
    [DataRow(1780d, 0.04, 20, 3904d, DisplayName = "Alexstrasza, level 20")]
    [DataRow(1780d, 0.04, 25, 4750d, DisplayName = "Alexstrasza, level 25")]
    [DataRow(1780d, 0.04, 30, 5780d, DisplayName = "Alexstrasza, level 30")]
    [DataRow(1442d, 0.04, 1, 1500d, DisplayName = "Lúcio, level 1")]
    [DataRow(1442d, 0.04, 5, 1755d, DisplayName = "Lúcio, level 5")]
    [DataRow(1442d, 0.04, 10, 2136d, DisplayName = "Lúcio, level 10")]
    [DataRow(1442d, 0.04, 15, 2599d, DisplayName = "Lúcio, level 15")]
    [DataRow(1442d, 0.04, 20, 3162d, DisplayName = "Lúcio, level 20")]
    [DataRow(1442d, 0.04, 25, 3848d, DisplayName = "Lúcio, level 25")]
    [DataRow(1442d, 0.04, 30, 4683d, DisplayName = "Lúcio, level 30")]
    [DataRow(685d, 0.04, 1, 713d, DisplayName = "Abathur, level 1")]
    [DataRow(685d, 0.04, 5, 834d, DisplayName = "Abathur, level 5")] // 833.56
    [DataRow(685d, 0.04, 10, 1015d, DisplayName = "Abathur, level 10")]
    [DataRow(685d, 0.04, 15, 1235d, DisplayName = "Abathur, level 15")]
    [DataRow(685d, 0.04, 20, 1503d, DisplayName = "Abathur, level 20")]
    [DataRow(685d, 0.04, 25, 1828d, DisplayName = "Abathur, level 25")]
    [DataRow(685d, 0.04, 30, 2225d, DisplayName = "Abathur, level 30")]
    public void Life_InGameReading_MatchesTheGame(double baseLife, double scaling, int level, double shown)
    {
        // act
        double value = LevelScalingReference.Life(baseLife, scaling, level);

        // assert
        value.Should().Be(shown);
    }

    // Hero life regen: stored per game loop, as the per-second LifeRegenRate rounded to the nearest step, then divided by 16 (rounded toward zero to a step).
    // That is scaled per level and shown per second (times 16) to 2 decimal places, halves to even. Readings are from the Hero life & regen sheet.
    // Diablo's and Gazlowe's regen per game loop is a step less than rounding to the nearest step gives, e.g. Diablo's 5.8853 is 24106 steps, 1506.625 per game loop, so 1506.
    // Negative regen (units that lose life over time) is rounded back toward zero at each level. Readings are from the Negative regen checks sheet.
    // Talent units were only read from their talent level. The rows marked exactly are halfway cases, which show halves round to even.
    [TestMethod]
    [DataRow(5.8853, 0.04, 5, 7.15, DisplayName = "Diablo, level 5")]
    [DataRow(5.8853, 0.04, 10, 8.69, DisplayName = "Diablo, level 10")]
    [DataRow(5.8853, 0.04, 15, 10.57, DisplayName = "Diablo, level 15")]
    [DataRow(5.8853, 0.04, 20, 12.85, DisplayName = "Diablo, level 20")]
    [DataRow(5.8853, 0.04, 25, 15.63, DisplayName = "Diablo, level 25")]
    [DataRow(5.8853, 0.04, 30, 19.01, DisplayName = "Diablo, level 30")]
    [DataRow(4.94, 0.04, 1, 5.13, DisplayName = "Gazlowe, level 1")]
    [DataRow(4.94, 0.04, 5, 6d, DisplayName = "Gazlowe, level 5")]
    [DataRow(4.94, 0.04, 15, 8.85, DisplayName = "Gazlowe, level 15")]
    [DataRow(4.94, 0.04, 25, 13.09, DisplayName = "Gazlowe, level 25")]
    [DataRow(4.94, 0.04, 30, 15.92, DisplayName = "Gazlowe, level 30")]
    [DataRow(-225d / 17, 0.04, 1, -13.76, DisplayName = "Abathur's Locust, level 1")]
    [DataRow(-225d / 17, 0.04, 2, -14.31, DisplayName = "Abathur's Locust, level 2")]
    [DataRow(-225d / 17, 0.04, 3, -14.88, DisplayName = "Abathur's Locust, level 3")]
    [DataRow(-225d / 17, 0.04, 4, -15.48, DisplayName = "Abathur's Locust, level 4")]
    [DataRow(-225d / 17, 0.04, 5, -16.09, DisplayName = "Abathur's Locust, level 5")]
    [DataRow(-225d / 17, 0.04, 6, -16.74, DisplayName = "Abathur's Locust, level 6")]
    [DataRow(-225d / 17, 0.04, 7, -17.41, DisplayName = "Abathur's Locust, level 7")]
    [DataRow(-225d / 17, 0.04, 8, -18.1, DisplayName = "Abathur's Locust, level 8")]
    [DataRow(-225d / 17, 0.04, 9, -18.82, DisplayName = "Abathur's Locust, level 9")]
    [DataRow(-225d / 17, 0.04, 10, -19.58, DisplayName = "Abathur's Locust, level 10")]
    [DataRow(-225d / 17, 0.04, 11, -20.36, DisplayName = "Abathur's Locust, level 11")]
    [DataRow(-225d / 17, 0.04, 12, -21.17, DisplayName = "Abathur's Locust, level 12")]
    [DataRow(-225d / 17, 0.04, 13, -22.02, DisplayName = "Abathur's Locust, level 13")]
    [DataRow(-225d / 17, 0.04, 14, -22.9, DisplayName = "Abathur's Locust, level 14")]
    [DataRow(-225d / 17, 0.04, 15, -23.81, DisplayName = "Abathur's Locust, level 15")]
    [DataRow(-225d / 17, 0.04, 16, -24.77, DisplayName = "Abathur's Locust, level 16")]
    [DataRow(-225d / 17, 0.04, 17, -25.75, DisplayName = "Abathur's Locust, level 17")]
    [DataRow(-225d / 17, 0.04, 18, -26.79, DisplayName = "Abathur's Locust, level 18")]
    [DataRow(-225d / 17, 0.04, 19, -27.86, DisplayName = "Abathur's Locust, level 19")]
    [DataRow(-225d / 17, 0.04, 20, -28.97, DisplayName = "Abathur's Locust, level 20")]
    [DataRow(-225d / 17, 0.04, 21, -30.12, DisplayName = "Abathur's Locust, level 21")] // exactly -30.125
    [DataRow(-225d / 17, 0.04, 22, -31.33, DisplayName = "Abathur's Locust, level 22")]
    [DataRow(-225d / 17, 0.04, 23, -32.58, DisplayName = "Abathur's Locust, level 23")]
    [DataRow(-225d / 17, 0.04, 24, -33.89, DisplayName = "Abathur's Locust, level 24")]
    [DataRow(-225d / 17, 0.04, 25, -35.24, DisplayName = "Abathur's Locust, level 25")]
    [DataRow(-225d / 17, 0.04, 26, -36.65, DisplayName = "Abathur's Locust, level 26")]
    [DataRow(-225d / 17, 0.04, 27, -38.12, DisplayName = "Abathur's Locust, level 27")]
    [DataRow(-225d / 17, 0.04, 28, -39.64, DisplayName = "Abathur's Locust, level 28")]
    [DataRow(-225d / 17, 0.04, 29, -41.23, DisplayName = "Abathur's Locust, level 29")]
    [DataRow(-225d / 17, 0.04, 30, -42.88, DisplayName = "Abathur's Locust, level 30")] // exactly -42.875
    [DataRow(-7.9421, 0.04, 15, -14.29, DisplayName = "Abathur's Locust (Bombard Strain), level 15")]
    [DataRow(-7.9421, 0.04, 20, -17.38, DisplayName = "Abathur's Locust (Bombard Strain), level 20")] // exactly -17.375
    [DataRow(-7.9421, 0.04, 25, -21.14, DisplayName = "Abathur's Locust (Bombard Strain), level 25")]
    [DataRow(-7.9421, 0.04, 30, -25.71, DisplayName = "Abathur's Locust (Bombard Strain), level 30")]
    [DataRow(-222d, 0.04, 1, -230.89, DisplayName = "Ragnaros's Molten Core, level 1")]
    [DataRow(-222d, 0.04, 2, -240.13, DisplayName = "Ragnaros's Molten Core, level 2")]
    [DataRow(-222d, 0.04, 3, -249.74, DisplayName = "Ragnaros's Molten Core, level 3")]
    [DataRow(-222d, 0.04, 4, -259.74, DisplayName = "Ragnaros's Molten Core, level 4")]
    [DataRow(-222d, 0.04, 5, -270.14, DisplayName = "Ragnaros's Molten Core, level 5")]
    [DataRow(-222d, 0.04, 10, -328.71, DisplayName = "Ragnaros's Molten Core, level 10")]
    [DataRow(-222d, 0.04, 15, -400d, DisplayName = "Ragnaros's Molten Core, level 15")]
    [DataRow(-222d, 0.04, 20, -486.74, DisplayName = "Ragnaros's Molten Core, level 20")]
    [DataRow(-222d, 0.04, 25, -592.3, DisplayName = "Ragnaros's Molten Core, level 25")]
    [DataRow(-222d, 0.04, 30, -720.75, DisplayName = "Ragnaros's Molten Core, level 30")]
    [DataRow(-36d, 0.04, 1, -37.44, DisplayName = "Zagara's Roach, level 1")]
    [DataRow(-36d, 0.04, 5, -43.8, DisplayName = "Zagara's Roach, level 5")]
    [DataRow(-36d, 0.04, 10, -53.29, DisplayName = "Zagara's Roach, level 10")]
    [DataRow(-36d, 0.04, 15, -64.84, DisplayName = "Zagara's Roach, level 15")]
    [DataRow(-36d, 0.04, 20, -78.89, DisplayName = "Zagara's Roach, level 20")]
    [DataRow(-36d, 0.04, 25, -96d, DisplayName = "Zagara's Roach, level 25")]
    [DataRow(-36d, 0.04, 30, -116.81, DisplayName = "Zagara's Roach, level 30")]
    [DataRow(-50d, 0.045, 1, -52.25, DisplayName = "Zagara's Hydralisk, level 1")]
    [DataRow(-50d, 0.045, 2, -54.59, DisplayName = "Zagara's Hydralisk, level 2")]
    [DataRow(-50d, 0.045, 3, -57.04, DisplayName = "Zagara's Hydralisk, level 3")]
    [DataRow(-50d, 0.045, 4, -59.6, DisplayName = "Zagara's Hydralisk, level 4")]
    [DataRow(-50d, 0.045, 5, -62.28, DisplayName = "Zagara's Hydralisk, level 5")]
    [DataRow(-50d, 0.045, 10, -77.57, DisplayName = "Zagara's Hydralisk, level 10")]
    [DataRow(-50d, 0.045, 15, -96.63, DisplayName = "Zagara's Hydralisk, level 15")]
    [DataRow(-50d, 0.045, 20, -120.36, DisplayName = "Zagara's Hydralisk, level 20")]
    [DataRow(-50d, 0.045, 25, -149.93, DisplayName = "Zagara's Hydralisk, level 25")]
    [DataRow(-50d, 0.045, 30, -186.77, DisplayName = "Zagara's Hydralisk, level 30")]
    [DataRow(-450d / 42, 0.045, 20, -25.73, DisplayName = "Zagara's Mutalisk, level 20")]
    [DataRow(-450d / 42, 0.045, 25, -32.05, DisplayName = "Zagara's Mutalisk, level 25")]
    [DataRow(-450d / 42, 0.045, 30, -39.92, DisplayName = "Zagara's Mutalisk, level 30")]
    [DataRow(-28.5, 0.04, 1, -29.64, DisplayName = "Anub'arak's Beetle, level 1")]
    [DataRow(-28.5, 0.04, 5, -34.67, DisplayName = "Anub'arak's Beetle, level 5")]
    [DataRow(-28.5, 0.04, 10, -42.18, DisplayName = "Anub'arak's Beetle, level 10")]
    [DataRow(-28.5, 0.04, 15, -51.32, DisplayName = "Anub'arak's Beetle, level 15")]
    [DataRow(-28.5, 0.04, 20, -62.44, DisplayName = "Anub'arak's Beetle, level 20")]
    [DataRow(-28.5, 0.04, 25, -75.98, DisplayName = "Anub'arak's Beetle, level 25")]
    [DataRow(-28.5, 0.04, 30, -92.45, DisplayName = "Anub'arak's Beetle, level 30")]
    [DataRow(-60d, 0.04, 10, -88.83, DisplayName = "Arthas's Ghoul and Tychus's Laser Drill, level 10")] // both read in game, with the same base and scaling
    [DataRow(-60d, 0.04, 15, -108.08, DisplayName = "Arthas's Ghoul and Tychus's Laser Drill, level 15")]
    [DataRow(-60d, 0.04, 20, -131.52, DisplayName = "Arthas's Ghoul and Tychus's Laser Drill, level 20")]
    [DataRow(-60d, 0.04, 25, -160.04, DisplayName = "Arthas's Ghoul and Tychus's Laser Drill, level 25")]
    [DataRow(-60d, 0.04, 30, -194.74, DisplayName = "Arthas's Ghoul and Tychus's Laser Drill, level 30")]
    [DataRow(-37.5, 0.04, 10, -55.51, DisplayName = "Azmodan's Demon Grunt, level 10")]
    [DataRow(-37.5, 0.04, 15, -67.54, DisplayName = "Azmodan's Demon Grunt, level 15")]
    [DataRow(-37.5, 0.04, 20, -82.18, DisplayName = "Azmodan's Demon Grunt, level 20")]
    [DataRow(-37.5, 0.04, 25, -99.99, DisplayName = "Azmodan's Demon Grunt, level 25")]
    [DataRow(-37.5, 0.04, 30, -121.66, DisplayName = "Azmodan's Demon Grunt, level 30")]
    [DataRow(-28.238, 0.04, 1, -29.36, DisplayName = "Azmodan's Demon Lieutenant, level 1")]
    [DataRow(-28.238, 0.04, 5, -34.35, DisplayName = "Azmodan's Demon Lieutenant, level 5")]
    [DataRow(-28.238, 0.04, 10, -41.79, DisplayName = "Azmodan's Demon Lieutenant, level 10")]
    [DataRow(-28.238, 0.04, 15, -50.85, DisplayName = "Azmodan's Demon Lieutenant, level 15")]
    [DataRow(-28.238, 0.04, 20, -61.87, DisplayName = "Azmodan's Demon Lieutenant, level 20")]
    [DataRow(-28.238, 0.04, 25, -75.27, DisplayName = "Azmodan's Demon Lieutenant, level 25")]
    [DataRow(-28.238, 0.04, 30, -91.59, DisplayName = "Azmodan's Demon Lieutenant, level 30")]
    [DataRow(-25.5881, 0.04, 1, -26.61, DisplayName = "Azmodan's Demon Warrior, level 1")]
    [DataRow(-25.5881, 0.04, 5, -31.12, DisplayName = "Azmodan's Demon Warrior, level 5")] // exactly -31.125
    [DataRow(-25.5881, 0.04, 10, -37.87, DisplayName = "Azmodan's Demon Warrior, level 10")]
    [DataRow(-25.5881, 0.04, 15, -46.07, DisplayName = "Azmodan's Demon Warrior, level 15")]
    [DataRow(-25.5881, 0.04, 20, -56.05, DisplayName = "Azmodan's Demon Warrior, level 20")]
    [DataRow(-25.5881, 0.04, 25, -68.2, DisplayName = "Azmodan's Demon Warrior, level 25")]
    [DataRow(-25.5881, 0.04, 30, -82.99, DisplayName = "Azmodan's Demon Warrior, level 30")]
    [DataRow(-30d, 0.05, 1, -31.5, DisplayName = "Gazlowe's Rock-It! Turret, level 1")]
    [DataRow(-30d, 0.05, 5, -38.29, DisplayName = "Gazlowe's Rock-It! Turret, level 5")]
    [DataRow(-30d, 0.05, 10, -48.86, DisplayName = "Gazlowe's Rock-It! Turret, level 10")]
    [DataRow(-30d, 0.05, 15, -62.37, DisplayName = "Gazlowe's Rock-It! Turret, level 15")]
    [DataRow(-30d, 0.05, 20, -79.62, DisplayName = "Gazlowe's Rock-It! Turret, level 20")]
    [DataRow(-30d, 0.05, 25, -101.63, DisplayName = "Gazlowe's Rock-It! Turret, level 25")]
    [DataRow(-30d, 0.05, 30, -129.73, DisplayName = "Gazlowe's Rock-It! Turret, level 30")]
    [DataRow(-29.9375, 0.04, 10, -44.31, DisplayName = "Jaina's Water Elemental, level 10")]
    [DataRow(-29.9375, 0.04, 15, -53.91, DisplayName = "Jaina's Water Elemental, level 15")]
    [DataRow(-29.9375, 0.04, 20, -65.59, DisplayName = "Jaina's Water Elemental, level 20")]
    [DataRow(-29.9375, 0.04, 25, -79.81, DisplayName = "Jaina's Water Elemental, level 25")]
    [DataRow(-29.9375, 0.04, 30, -97.11, DisplayName = "Jaina's Water Elemental, level 30")]
    [DataRow(-45d, 0.04, 10, -66.61, DisplayName = "Kerrigan's Ultralisk, level 10")]
    [DataRow(-45d, 0.04, 15, -81.05, DisplayName = "Kerrigan's Ultralisk, level 15")]
    [DataRow(-45d, 0.04, 20, -98.62, DisplayName = "Kerrigan's Ultralisk, level 20")]
    [DataRow(-45d, 0.04, 25, -120d, DisplayName = "Kerrigan's Ultralisk, level 25")]
    [DataRow(-45d, 0.04, 30, -146.02, DisplayName = "Kerrigan's Ultralisk, level 30")]
    [DataRow(-50d, 0.04, 1, -52d, DisplayName = "Malfurion's Treant, level 1")]
    [DataRow(-50d, 0.04, 5, -60.84, DisplayName = "Malfurion's Treant, level 5")]
    [DataRow(-50d, 0.04, 10, -74.02, DisplayName = "Malfurion's Treant, level 10")]
    [DataRow(-50d, 0.04, 15, -90.06, DisplayName = "Malfurion's Treant, level 15")]
    [DataRow(-50d, 0.04, 20, -109.59, DisplayName = "Malfurion's Treant, level 20")]
    [DataRow(-50d, 0.04, 25, -133.35, DisplayName = "Malfurion's Treant, level 25")]
    [DataRow(-50d, 0.04, 30, -162.26, DisplayName = "Malfurion's Treant, level 30")]
    [DataRow(-68.9653, 0.04, 10, -102.11, DisplayName = "Nazeebo's Gargantuan, level 10")]
    [DataRow(-68.9653, 0.04, 15, -124.24, DisplayName = "Nazeebo's Gargantuan, level 15")]
    [DataRow(-68.9653, 0.04, 20, -151.18, DisplayName = "Nazeebo's Gargantuan, level 20")]
    [DataRow(-68.9653, 0.04, 25, -183.96, DisplayName = "Nazeebo's Gargantuan, level 25")]
    [DataRow(-68.9653, 0.04, 30, -223.85, DisplayName = "Nazeebo's Gargantuan, level 30")]
    [DataRow(-100d, 0.04, 10, -148.07, DisplayName = "Nazeebo's Zombie (Dead Rush), level 10")]
    [DataRow(-100d, 0.04, 15, -180.17, DisplayName = "Nazeebo's Zombie (Dead Rush), level 15")]
    [DataRow(-100d, 0.04, 20, -219.23, DisplayName = "Nazeebo's Zombie (Dead Rush), level 20")]
    [DataRow(-100d, 0.04, 25, -266.78, DisplayName = "Nazeebo's Zombie (Dead Rush), level 25")]
    [DataRow(-100d, 0.04, 30, -324.62, DisplayName = "Nazeebo's Zombie (Dead Rush), level 30")] // exactly -324.625
    [DataRow(-75d, 0.04, 10, -111.04, DisplayName = "Xal'atath's Void Convergence portal, level 10")]
    [DataRow(-75d, 0.04, 15, -135.11, DisplayName = "Xal'atath's Void Convergence portal, level 15")]
    [DataRow(-75d, 0.04, 20, -164.4, DisplayName = "Xal'atath's Void Convergence portal, level 20")]
    [DataRow(-75d, 0.04, 25, -200.05, DisplayName = "Xal'atath's Void Convergence portal, level 25")]
    [DataRow(-75d, 0.04, 30, -243.42, DisplayName = "Xal'atath's Void Convergence portal, level 30")]
    [DataRow(-33.3333, 0.04, 10, -49.34, DisplayName = "Xal'atath's Void Minion, level 10")]
    [DataRow(-33.3333, 0.04, 15, -60.02, DisplayName = "Xal'atath's Void Minion, level 15")]
    [DataRow(-33.3333, 0.04, 20, -73.03, DisplayName = "Xal'atath's Void Minion, level 20")]
    [DataRow(-33.3333, 0.04, 25, -88.86, DisplayName = "Xal'atath's Void Minion, level 25")]
    [DataRow(-33.3333, 0.04, 30, -108.12, DisplayName = "Xal'atath's Void Minion, level 30")]
    [DataRow(-1d, 0.04, 1, -1.04, DisplayName = "Zagara's Creep Tumor, level 1")]
    [DataRow(-1d, 0.04, 5, -1.21, DisplayName = "Zagara's Creep Tumor, level 5")]
    [DataRow(-1d, 0.04, 10, -1.46, DisplayName = "Zagara's Creep Tumor, level 10")]
    [DataRow(-1d, 0.04, 15, -1.76, DisplayName = "Zagara's Creep Tumor, level 15")]
    [DataRow(-1d, 0.04, 20, -2.14, DisplayName = "Zagara's Creep Tumor, level 20")]
    [DataRow(-1d, 0.04, 25, -2.59, DisplayName = "Zagara's Creep Tumor, level 25")]
    [DataRow(-1d, 0.04, 30, -3.13, DisplayName = "Zagara's Creep Tumor, level 30")]
    [DataRow(4.4882, 0.045, 1, 4.69, DisplayName = "The Butcher, level 1")]
    [DataRow(4.4882, 0.045, 5, 5.58, DisplayName = "The Butcher, level 5")]
    [DataRow(4.4882, 0.045, 10, 6.95, DisplayName = "The Butcher, level 10")]
    [DataRow(4.4882, 0.045, 15, 8.64, DisplayName = "The Butcher, level 15")]
    [DataRow(4.4882, 0.045, 20, 10.76, DisplayName = "The Butcher, level 20")]
    [DataRow(4.4882, 0.045, 25, 13.39, DisplayName = "The Butcher, level 25")]
    [DataRow(4.4882, 0.045, 30, 16.68, DisplayName = "The Butcher, level 30")]
    [DataRow(6.1445, 0.045, 1, 6.42, DisplayName = "Cho, level 1")]
    [DataRow(6.1445, 0.045, 5, 7.64, DisplayName = "Cho, level 5")]
    [DataRow(6.1445, 0.045, 10, 9.51, DisplayName = "Cho, level 10")]
    [DataRow(6.1445, 0.045, 15, 11.84, DisplayName = "Cho, level 15")]
    [DataRow(6.1445, 0.045, 20, 14.74, DisplayName = "Cho, level 20")]
    [DataRow(6.1445, 0.045, 25, 18.36, DisplayName = "Cho, level 25")]
    [DataRow(6.1445, 0.045, 30, 22.86, DisplayName = "Cho, level 30")]
    [DataRow(5.7304, 0.04, 1, 5.96, DisplayName = "Arthas, level 1")]
    [DataRow(5.7304, 0.04, 5, 6.96, DisplayName = "Arthas, level 5")]
    [DataRow(5.7304, 0.04, 10, 8.47, DisplayName = "Arthas, level 10")]
    [DataRow(5.7304, 0.04, 15, 10.29, DisplayName = "Arthas, level 15")]
    [DataRow(5.7304, 0.04, 20, 12.52, DisplayName = "Arthas, level 20")]
    [DataRow(5.7304, 0.04, 25, 15.22, DisplayName = "Arthas, level 25")]
    [DataRow(5.7304, 0.04, 30, 18.52, DisplayName = "Arthas, level 30")]
    [DataRow(5.7617, 0.04, 1, 5.99, DisplayName = "Muradin, level 1")]
    [DataRow(5.7617, 0.04, 5, 7d, DisplayName = "Muradin, level 5")]
    [DataRow(5.7617, 0.04, 10, 8.51, DisplayName = "Muradin, level 10")]
    [DataRow(5.7617, 0.04, 15, 10.34, DisplayName = "Muradin, level 15")]
    [DataRow(5.7617, 0.04, 20, 12.58, DisplayName = "Muradin, level 20")]
    [DataRow(5.7617, 0.04, 25, 15.3, DisplayName = "Muradin, level 25")]
    [DataRow(5.7617, 0.04, 30, 18.61, DisplayName = "Muradin, level 30")]
    [DataRow(9.2705, 0.04, 1, 9.64, DisplayName = "Alexstrasza, level 1")]
    [DataRow(9.2705, 0.04, 5, 11.27, DisplayName = "Alexstrasza, level 5")]
    [DataRow(9.2705, 0.04, 10, 13.7, DisplayName = "Alexstrasza, level 10")]
    [DataRow(9.2705, 0.04, 15, 16.66, DisplayName = "Alexstrasza, level 15")]
    [DataRow(9.2705, 0.04, 20, 20.27, DisplayName = "Alexstrasza, level 20")]
    [DataRow(9.2705, 0.04, 25, 24.65, DisplayName = "Alexstrasza, level 25")]
    [DataRow(9.2705, 0.04, 30, 29.98, DisplayName = "Alexstrasza, level 30")]
    [DataRow(3d, 0.04, 1, 3.12, DisplayName = "Lúcio, level 1")]
    [DataRow(3d, 0.04, 5, 3.64, DisplayName = "Lúcio, level 5")]
    [DataRow(3d, 0.04, 10, 4.41, DisplayName = "Lúcio, level 10")]
    [DataRow(3d, 0.04, 15, 5.36, DisplayName = "Lúcio, level 15")]
    [DataRow(3d, 0.04, 20, 6.51, DisplayName = "Lúcio, level 20")]
    [DataRow(3d, 0.04, 25, 7.92, DisplayName = "Lúcio, level 25")]
    [DataRow(3d, 0.04, 30, 9.62, DisplayName = "Lúcio, level 30")]
    [DataRow(1.4257, 0.04, 1, 1.48, DisplayName = "Abathur, level 1")]
    [DataRow(1.4257, 0.04, 5, 1.73, DisplayName = "Abathur, level 5")]
    [DataRow(1.4257, 0.04, 10, 2.09, DisplayName = "Abathur, level 10")]
    [DataRow(1.4257, 0.04, 15, 2.54, DisplayName = "Abathur, level 15")]
    [DataRow(1.4257, 0.04, 20, 3.09, DisplayName = "Abathur, level 20")]
    [DataRow(1.4257, 0.04, 25, 3.74, DisplayName = "Abathur, level 25")]
    [DataRow(1.4257, 0.04, 30, 4.54, DisplayName = "Abathur, level 30")]
    public void LifeRegen_InGameReading_MatchesTheGame(double baseRegenPerSecond, double scaling, int level, double shown)
    {
        // act
        double value = LevelScalingReference.LifeRegen(baseRegenPerSecond, scaling, level);

        // assert
        value.Should().Be(shown);
    }

    // Life regen formulas as HDP writes them in its hero and unit data (life.regenRateFormula): scaledRegen(regen per game loop,scaling)*16,
    // shown to 2 decimal places, halves to even. The readings are the same as for LifeRegen_InGameReading_MatchesTheGame.
    [TestMethod]
    [DataRow("scaledRegen(0.1875,0.0400390625)*16", 30, 9.62, DisplayName = "Lúcio, level 30")] // exactly 9.625
    [DataRow("scaledRegen(0.089111328125,0.0400390625)*16", 30, 4.54, DisplayName = "Abathur, level 30")]
    [DataRow("scaledRegen(0.36767578125,0.0400390625)*16", 10, 8.69, DisplayName = "Diablo, level 10")]
    [DataRow("scaledRegen(0.36767578125,0.0400390625)*16", 30, 19.01, DisplayName = "Diablo, level 30")]
    [DataRow("scaledRegen(0.30859375,0.0400390625)*16", 1, 5.13, DisplayName = "Gazlowe, level 1")]
    [DataRow("scaledRegen(0.30859375,0.0400390625)*16", 30, 15.92, DisplayName = "Gazlowe, level 30")]
    [DataRow("scaledRegen(-0.8271484375,0.0400390625)*16", 1, -13.76, DisplayName = "Abathur's Locust, level 1")]
    [DataRow("scaledRegen(-0.8271484375,0.0400390625)*16", 30, -42.88, DisplayName = "Abathur's Locust, level 30")]
    [DataRow("scaledRegen(-13.875,0.0400390625)*16", 15, -400d, DisplayName = "Ragnaros's Molten Core, level 15")]
    [DataRow("scaledRegen(-13.875,0.0400390625)*16", 30, -720.75, DisplayName = "Ragnaros's Molten Core, level 30")]
    [DataRow("scaledRegen(-2.25,0.0400390625)*16", 30, -116.81, DisplayName = "Zagara's Roach, level 30")]
    [DataRow("scaledRegen(-3.125,0.044921875)*16", 1, -52.25, DisplayName = "Zagara's Hydralisk, level 1")]
    [DataRow("scaledRegen(-3.125,0.044921875)*16", 30, -186.77, DisplayName = "Zagara's Hydralisk, level 30")] // scaled() would give -186.96
    [DataRow("scaledRegen(-0.66943359375,0.044921875)*16", 30, -39.92, DisplayName = "Zagara's Mutalisk, level 30")]
    public void LifeRegenFormula_InGameReading_MatchesTheGame(string formula, int level, double shown)
    {
        // act
        double value = LevelScalingReference.FormulaValue(formula, 2, level);

        // assert
        value.Should().Be(shown);
    }

    // Attack damage: the scaled weapon damage, shown to 1 decimal place. Readings are from the Weapon & shield checks and Damage per level checks sheets.
    [TestMethod]
    [DataRow(180d, 0.04, 1, 187.2, DisplayName = "Ragnaros, level 1")]
    [DataRow(95d, 0.04, 1, 98.8, DisplayName = "Arthas, level 1")]
    [DataRow(70d, 0.04, 1, 72.8, DisplayName = "Valla, level 1")]
    [DataRow(160d, 0.04, 20, 350.8, DisplayName = "Alarak, level 20")]
    [DataRow(160d, 0.04, 30, 519.5, DisplayName = "Alarak, level 30")]
    [DataRow(66d, 0.04, 30, 214.3, DisplayName = "Mephisto, level 30")]
    [DataRow(198d, 0.04, 30, 642.9, DisplayName = "Hanzo, level 30")]
    [DataRow(130d, 0.045, 30, 485.8, DisplayName = "Cho, level 30")]
    [DataRow(26d, 0.04, 10, 38.5, DisplayName = "Abathur, level 10")]
    [DataRow(83d, 0.04, 30, 269.5, DisplayName = "Fenix and Zagara, level 30")] // both read in game, with the same base and scaling
    [DataRow(33d, 0.04, 30, 107.1, DisplayName = "Probius, level 30")]
    [DataRow(50d, 0.04, 30, 162.3, DisplayName = "Tychus, level 30")]
    [DataRow(84d, 0.04, 30, 272.7, DisplayName = "Sonya, level 30")]
    [DataRow(14d, 0.04, 26, 38.8, DisplayName = "Tassadar, level 26")]
    [DataRow(82d, 0.04, 28, 246.1, DisplayName = "Chromie, level 28")]
    [DataRow(75d, 0.04, 29, 234.1, DisplayName = "Uther, level 29")]

    // level sweep: levels 1, 5, 10, 15, 20, 25 and 30 (the level sweep rows of the Weapon & shield checks sheet), except readings already above.
    // Fenix and Zagara have the same base and scaling and were read the same at every level, so they share rows.
    [DataRow(26d, 0.04, 1, 27.0, DisplayName = "Abathur, level 1")]
    [DataRow(26d, 0.04, 5, 31.6, DisplayName = "Abathur, level 5")]
    [DataRow(26d, 0.04, 15, 46.8, DisplayName = "Abathur, level 15")]
    [DataRow(26d, 0.04, 20, 57.0, DisplayName = "Abathur, level 20")]
    [DataRow(26d, 0.04, 25, 69.4, DisplayName = "Abathur, level 25")]
    [DataRow(26d, 0.04, 30, 84.4, DisplayName = "Abathur, level 30")]
    [DataRow(160d, 0.04, 1, 166.4, DisplayName = "Alarak, level 1")]
    [DataRow(160d, 0.04, 5, 194.7, DisplayName = "Alarak, level 5")]
    [DataRow(160d, 0.04, 10, 236.9, DisplayName = "Alarak, level 10")]
    [DataRow(160d, 0.04, 15, 288.3, DisplayName = "Alarak, level 15")]
    [DataRow(160d, 0.04, 25, 426.9, DisplayName = "Alarak, level 25")]
    [DataRow(95d, 0.04, 5, 115.6, DisplayName = "Arthas, level 5")]
    [DataRow(95d, 0.04, 10, 140.7, DisplayName = "Arthas, level 10")]
    [DataRow(95d, 0.04, 15, 171.2, DisplayName = "Arthas, level 15")]
    [DataRow(95d, 0.04, 20, 208.3, DisplayName = "Arthas, level 20")]
    [DataRow(95d, 0.04, 25, 253.5, DisplayName = "Arthas, level 25")]
    [DataRow(95d, 0.04, 30, 308.5, DisplayName = "Arthas, level 30")]
    [DataRow(130d, 0.045, 1, 135.8, DisplayName = "Cho, level 1")]
    [DataRow(130d, 0.045, 5, 161.9, DisplayName = "Cho, level 5")]
    [DataRow(130d, 0.045, 10, 201.7, DisplayName = "Cho, level 10")]
    [DataRow(130d, 0.045, 15, 251.3, DisplayName = "Cho, level 15")]
    [DataRow(130d, 0.045, 20, 313.1, DisplayName = "Cho, level 20")]
    [DataRow(130d, 0.045, 25, 390.0, DisplayName = "Cho, level 25")]
    [DataRow(82d, 0.04, 1, 85.3, DisplayName = "Chromie, level 1")]
    [DataRow(82d, 0.04, 5, 99.8, DisplayName = "Chromie, level 5")]
    [DataRow(82d, 0.04, 10, 121.4, DisplayName = "Chromie, level 10")]
    [DataRow(82d, 0.04, 15, 147.8, DisplayName = "Chromie, level 15")]
    [DataRow(82d, 0.04, 20, 179.8, DisplayName = "Chromie, level 20")]
    [DataRow(82d, 0.04, 25, 218.8, DisplayName = "Chromie, level 25")]
    [DataRow(82d, 0.04, 30, 266.3, DisplayName = "Chromie, level 30")]
    [DataRow(83d, 0.04, 1, 86.3, DisplayName = "Fenix and Zagara, level 1")]
    [DataRow(83d, 0.04, 5, 101.0, DisplayName = "Fenix and Zagara, level 5")]
    [DataRow(83d, 0.04, 10, 122.9, DisplayName = "Fenix and Zagara, level 10")]
    [DataRow(83d, 0.04, 15, 149.6, DisplayName = "Fenix and Zagara, level 15")]
    [DataRow(83d, 0.04, 20, 182.0, DisplayName = "Fenix and Zagara, level 20")]
    [DataRow(83d, 0.04, 25, 221.5, DisplayName = "Fenix and Zagara, level 25")]
    [DataRow(198d, 0.04, 1, 205.9, DisplayName = "Hanzo, level 1")]
    [DataRow(198d, 0.04, 5, 240.9, DisplayName = "Hanzo, level 5")]
    [DataRow(198d, 0.04, 10, 293.2, DisplayName = "Hanzo, level 10")]
    [DataRow(198d, 0.04, 15, 356.8, DisplayName = "Hanzo, level 15")]
    [DataRow(198d, 0.04, 20, 434.2, DisplayName = "Hanzo, level 20")]
    [DataRow(198d, 0.04, 25, 528.3, DisplayName = "Hanzo, level 25")]
    [DataRow(66d, 0.04, 1, 68.6, DisplayName = "Mephisto, level 1")]
    [DataRow(66d, 0.04, 5, 80.3, DisplayName = "Mephisto, level 5")]
    [DataRow(66d, 0.04, 10, 97.7, DisplayName = "Mephisto, level 10")]
    [DataRow(66d, 0.04, 15, 118.9, DisplayName = "Mephisto, level 15")]
    [DataRow(66d, 0.04, 20, 144.7, DisplayName = "Mephisto, level 20")]
    [DataRow(66d, 0.04, 25, 176.1, DisplayName = "Mephisto, level 25")]
    [DataRow(33d, 0.04, 1, 34.3, DisplayName = "Probius, level 1")]
    [DataRow(33d, 0.04, 5, 40.2, DisplayName = "Probius, level 5")]
    [DataRow(33d, 0.04, 10, 48.9, DisplayName = "Probius, level 10")]
    [DataRow(33d, 0.04, 15, 59.5, DisplayName = "Probius, level 15")]
    [DataRow(33d, 0.04, 20, 72.4, DisplayName = "Probius, level 20")]
    [DataRow(33d, 0.04, 25, 88.1, DisplayName = "Probius, level 25")]
    [DataRow(180d, 0.04, 5, 219.0, DisplayName = "Ragnaros, level 5")]
    [DataRow(180d, 0.04, 10, 266.5, DisplayName = "Ragnaros, level 10")]
    [DataRow(180d, 0.04, 15, 324.4, DisplayName = "Ragnaros, level 15")]
    [DataRow(180d, 0.04, 20, 394.7, DisplayName = "Ragnaros, level 20")]
    [DataRow(180d, 0.04, 25, 480.3, DisplayName = "Ragnaros, level 25")]
    [DataRow(180d, 0.04, 30, 584.5, DisplayName = "Ragnaros, level 30")]
    [DataRow(84d, 0.04, 1, 87.4, DisplayName = "Sonya, level 1")]
    [DataRow(84d, 0.04, 5, 102.2, DisplayName = "Sonya, level 5")]
    [DataRow(84d, 0.04, 10, 124.4, DisplayName = "Sonya, level 10")]
    [DataRow(84d, 0.04, 15, 151.4, DisplayName = "Sonya, level 15")]
    [DataRow(84d, 0.04, 20, 184.2, DisplayName = "Sonya, level 20")]
    [DataRow(84d, 0.04, 25, 224.1, DisplayName = "Sonya, level 25")]
    [DataRow(14d, 0.04, 1, 14.6, DisplayName = "Tassadar, level 1")]
    [DataRow(14d, 0.04, 5, 17.0, DisplayName = "Tassadar, level 5")]
    [DataRow(14d, 0.04, 10, 20.7, DisplayName = "Tassadar, level 10")]
    [DataRow(14d, 0.04, 15, 25.2, DisplayName = "Tassadar, level 15")]
    [DataRow(14d, 0.04, 20, 30.7, DisplayName = "Tassadar, level 20")]
    [DataRow(14d, 0.04, 25, 37.4, DisplayName = "Tassadar, level 25")]
    [DataRow(14d, 0.04, 30, 45.5, DisplayName = "Tassadar, level 30")]
    [DataRow(50d, 0.04, 1, 52.0, DisplayName = "Tychus, level 1")]
    [DataRow(50d, 0.04, 5, 60.8, DisplayName = "Tychus, level 5")]
    [DataRow(50d, 0.04, 10, 74.0, DisplayName = "Tychus, level 10")]
    [DataRow(50d, 0.04, 15, 90.1, DisplayName = "Tychus, level 15")]
    [DataRow(50d, 0.04, 20, 109.6, DisplayName = "Tychus, level 20")]
    [DataRow(50d, 0.04, 25, 133.4, DisplayName = "Tychus, level 25")]
    [DataRow(75d, 0.04, 1, 78.0, DisplayName = "Uther, level 1")]
    [DataRow(75d, 0.04, 5, 91.3, DisplayName = "Uther, level 5")]
    [DataRow(75d, 0.04, 10, 111.1, DisplayName = "Uther, level 10")]
    [DataRow(75d, 0.04, 15, 135.1, DisplayName = "Uther, level 15")]
    [DataRow(75d, 0.04, 20, 164.5, DisplayName = "Uther, level 20")]
    [DataRow(75d, 0.04, 25, 200.1, DisplayName = "Uther, level 25")]
    [DataRow(75d, 0.04, 30, 243.5, DisplayName = "Uther, level 30")]
    [DataRow(70d, 0.04, 5, 85.2, DisplayName = "Valla, level 5")]
    [DataRow(70d, 0.04, 10, 103.7, DisplayName = "Valla, level 10")]
    [DataRow(70d, 0.04, 15, 126.1, DisplayName = "Valla, level 15")]
    [DataRow(70d, 0.04, 20, 153.5, DisplayName = "Valla, level 20")]
    [DataRow(70d, 0.04, 25, 186.8, DisplayName = "Valla, level 25")]
    [DataRow(70d, 0.04, 30, 227.3, DisplayName = "Valla, level 30")]
    public void AttackDamage_InGameReading_MatchesTheGame(double baseDamage, double scaling, int level, double shown)
    {
        // act
        double value = LevelScalingReference.AttackDamage(baseDamage, scaling, level);

        // assert
        value.Should().Be(shown);
    }

    // Shields: the scaled ShieldsMax, shown rounded down. Readings are from the Weapon & shield checks sheet.
    [TestMethod]
    [DataRow(760d, 0.04, 1, 790d, DisplayName = "Fenix, level 1")]
    [DataRow(760d, 0.04, 5, 924d, DisplayName = "Fenix, level 5")] // 924.83
    [DataRow(760d, 0.04, 10, 1125d, DisplayName = "Fenix, level 10")]
    [DataRow(760d, 0.04, 15, 1369d, DisplayName = "Fenix, level 15")]
    [DataRow(760d, 0.04, 20, 1666d, DisplayName = "Fenix, level 20")]
    [DataRow(760d, 0.04, 25, 2027d, DisplayName = "Fenix, level 25")] // 2027.93
    [DataRow(760d, 0.04, 30, 2467d, DisplayName = "Fenix, level 30")]
    public void Shields_InGameReading_MatchesTheGame(double baseShields, double scaling, int level, double shown)
    {
        // act
        double value = LevelScalingReference.Shields(baseShields, scaling, level);

        // assert
        value.Should().Be(shown);
    }
}
