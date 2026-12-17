namespace Heroes.StormData.StormMath.Tests;

/// <summary>
/// Checks the value-at-a-level calculation (see <see cref="LevelScalingReference"/>) against values read in game.
/// </summary>
/// <remarks>
/// All readings were taken in game on build 98785, from 2026-12-05 to 2026-12-07. They are all in the Data\ingame-scale-checks.xlsx workbook
/// (sheets Ability tooltips, Scaled value checks, Hero life &amp; regen, Weapon &amp; shield checks, Damage per level checks).
/// </remarks>
[TestClass]
public sealed class InGameLevelScalingTests
{
    // Tooltips: the formula and precision are what Heroes.StormData writes for the tooltip (as in its gamestrings for build 98858).
    // Each scaled() is worked out at the level, then the formula in doubles, then rounded to the precision, halves to even.
    // Readings are from the Ability tooltips and Scaled value checks sheets.
    [TestMethod]
    [DataRow("scaled(5000,0.0400390625)", 0, 20, 10964d, DisplayName = "Ragnaros Molten Core health, level 20")]
    [DataRow("scaled(5000,0.0400390625)", 0, 30, 16235d, DisplayName = "Ragnaros Molten Core health, level 30")]
    [DataRow("scaled(1000,0.0400390625)", 0, 20, 2193d, DisplayName = "Muradin Avatar health, level 20")]
    [DataRow("scaled(1000,0.0400390625)", 0, 30, 3247d, DisplayName = "Muradin Avatar health, level 30")]
    [DataRow("scaled(31,0.0400390625)*48", 0, 16, 2789d, DisplayName = "Lúcio Sound Barrier shield, level 16")]
    [DataRow("scaled(31,0.0400390625)*48", 0, 20, 3263d, DisplayName = "Lúcio Sound Barrier shield, level 20")]
    [DataRow("scaled(31,0.0400390625)*48", 0, 28, 4467d, DisplayName = "Lúcio Sound Barrier shield, level 28")]
    [DataRow("scaled(31,0.0400390625)*48", 0, 30, 4831d, DisplayName = "Lúcio Sound Barrier shield, level 30")]
    [DataRow("scaled(1100,0.0400390625)", 0, 20, 2412d, DisplayName = "D.Va Self-Destruct max damage, level 20")]
    [DataRow("scaled(1100,0.0400390625)", 0, 30, 3572d, DisplayName = "D.Va Self-Destruct max damage, level 30")]
    [DataRow("scaled(475,0.047607421875)", 0, 20, 1204d, DisplayName = "Falstad Hinterland Blast, level 20")]
    [DataRow("scaled(475,0.047607421875)", 0, 30, 1917d, DisplayName = "Falstad Hinterland Blast, level 30")]
    [DataRow("scaled(34,0.044921875)*6", 0, 20, 491d, DisplayName = "Gul'dan Corruption, level 20")]
    [DataRow("scaled(34,0.044921875)*6", 0, 30, 762d, DisplayName = "Gul'dan Corruption, level 30")]
    [DataRow("scaled(320,0.02490234375)", 0, 20, 523d, DisplayName = "Kel'Thuzad Shadow Fissure, level 20")]
    [DataRow("scaled(320,0.02490234375)", 0, 30, 669d, DisplayName = "Kel'Thuzad Shadow Fissure, level 30")]
    [DataRow("scaled(137,0.0400390625)*100", 0, 20, 30041d, DisplayName = "Murky ...And a Shark Too! %, level 20")]
    [DataRow("scaled(137,0.0400390625)*100", 0, 21, 31243d, DisplayName = "Murky ...And a Shark Too! %, level 21")]
    [DataRow("scaled(137,0.0400390625)*100", 0, 22, 32494d, DisplayName = "Murky ...And a Shark Too! %, level 22")]
    [DataRow("scaled(137,0.0400390625)*100", 0, 23, 33795d, DisplayName = "Murky ...And a Shark Too! %, level 23")]
    [DataRow("scaled(137,0.0400390625)*100", 0, 24, 35149d, DisplayName = "Murky ...And a Shark Too! %, level 24")]
    [DataRow("scaled(137,0.0400390625)*100", 0, 26, 38020d, DisplayName = "Murky ...And a Shark Too! %, level 26")]
    [DataRow("scaled(137,0.0400390625)*100", 0, 30, 44484d, DisplayName = "Murky ...And a Shark Too! %, level 30")]
    [DataRow("scaled(320,0.0400390625)+(scaled(320,0.0400390625)*(0.0332*33))", 0, 0, 671d, DisplayName = "Xal'atath Void Eruption explosion, base value (Hero Collection)")]
    [DataRow("scaled(320,0.0400390625)+(scaled(320,0.0400390625)*(0.0332*33))", 0, 20, 1470d, DisplayName = "Xal'atath Void Eruption explosion, level 20")]
    [DataRow("scaled(320,0.0400390625)+(scaled(320,0.0400390625)*(0.0332*33))", 0, 22, 1591d, DisplayName = "Xal'atath Void Eruption explosion, level 22")]
    [DataRow("scaled(320,0.0400390625)+(scaled(320,0.0400390625)*(0.0332*33))", 0, 24, 1720d, DisplayName = "Xal'atath Void Eruption explosion, level 24")]
    [DataRow("scaled(320,0.0400390625)+(scaled(320,0.0400390625)*(0.0332*33))", 0, 27, 1936d, DisplayName = "Xal'atath Void Eruption explosion, level 27")]
    [DataRow("scaled(320,0.0400390625)+(scaled(320,0.0400390625)*(0.0332*33))", 0, 29, 2094d, DisplayName = "Xal'atath Void Eruption explosion, level 29")]
    [DataRow("scaled(320,0.0400390625)+(scaled(320,0.0400390625)*(0.0332*33))", 0, 30, 2177d, DisplayName = "Xal'atath Void Eruption explosion, level 30")]
    [DataRow("scaled(140,0.0400390625)*(1+(-0.7))", 0, 1, 44d, DisplayName = "Yrel Righteous Hammer uncharged, level 1")]
    [DataRow("scaled(140,0.0400390625)*(1+(-0.7))", 0, 8, 57d, DisplayName = "Yrel Righteous Hammer uncharged, level 8")]
    [DataRow("scaled(140,0.0400390625)*(1+(-0.7))", 0, 19, 89d, DisplayName = "Yrel Righteous Hammer uncharged, level 19")]
    [DataRow("scaled(140,0.0400390625)*(1+(-0.7))", 0, 20, 92d, DisplayName = "Yrel Righteous Hammer uncharged, level 20")]
    [DataRow("scaled(140,0.0400390625)*(1+(-0.7))", 0, 22, 100d, DisplayName = "Yrel Righteous Hammer uncharged, level 22")]
    [DataRow("scaled(140,0.0400390625)*(1+(-0.7))", 0, 24, 108d, DisplayName = "Yrel Righteous Hammer uncharged, level 24")]
    [DataRow("scaled(160,0.0400390625)*(1+(-0.7))", 0, 1, 50d, DisplayName = "Yrel Vindication uncharged, level 1")]
    [DataRow("scaled(160,0.0400390625)*(1+(-0.7))", 0, 17, 94d, DisplayName = "Yrel Vindication uncharged, level 17")]
    [DataRow("scaled(160,0.0400390625)*(1+(-0.7))", 0, 18, 97d, DisplayName = "Yrel Vindication uncharged, level 18")]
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
    [DataRow(2154d, 0.045, 10, 3343d, DisplayName = "The Butcher, level 10")]
    [DataRow(2154d, 0.045, 20, 5188d, DisplayName = "The Butcher, level 20")]
    [DataRow(2154d, 0.045, 30, 8050d, DisplayName = "The Butcher, level 30")]
    [DataRow(2950d, 0.045, 1, 3083d, DisplayName = "Cho, level 1")]
    [DataRow(2950d, 0.045, 10, 4578d, DisplayName = "Cho, level 10")]
    [DataRow(2950d, 0.045, 20, 7104d, DisplayName = "Cho, level 20")]
    [DataRow(2950d, 0.045, 30, 11024d, DisplayName = "Cho, level 30")]
    [DataRow(2750d, 0.04, 1, 2861d, DisplayName = "Arthas, level 1")]
    [DataRow(2750d, 0.04, 10, 4073d, DisplayName = "Arthas, level 10")]
    [DataRow(2750d, 0.04, 20, 6031d, DisplayName = "Arthas, level 20")]
    [DataRow(2750d, 0.04, 30, 8930d, DisplayName = "Arthas, level 30")]
    [DataRow(2765d, 0.04, 1, 2876d, DisplayName = "Muradin, level 1")]
    [DataRow(2765d, 0.04, 10, 4095d, DisplayName = "Muradin, level 10")]
    [DataRow(2765d, 0.04, 20, 6064d, DisplayName = "Muradin, level 20")]
    [DataRow(2765d, 0.04, 30, 8979d, DisplayName = "Muradin, level 30")]
    [DataRow(1780d, 0.04, 1, 1852d, DisplayName = "Alexstrasza, level 1")]
    [DataRow(1780d, 0.04, 10, 2636d, DisplayName = "Alexstrasza, level 10")]
    [DataRow(1780d, 0.04, 20, 3904d, DisplayName = "Alexstrasza, level 20")]
    [DataRow(1780d, 0.04, 30, 5780d, DisplayName = "Alexstrasza, level 30")]
    [DataRow(1442d, 0.04, 1, 1500d, DisplayName = "Lúcio, level 1")]
    [DataRow(1442d, 0.04, 10, 2136d, DisplayName = "Lúcio, level 10")]
    [DataRow(1442d, 0.04, 20, 3162d, DisplayName = "Lúcio, level 20")]
    [DataRow(1442d, 0.04, 30, 4683d, DisplayName = "Lúcio, level 30")]
    [DataRow(685d, 0.04, 1, 713d, DisplayName = "Abathur, level 1")]
    [DataRow(685d, 0.04, 10, 1015d, DisplayName = "Abathur, level 10")]
    [DataRow(685d, 0.04, 20, 1503d, DisplayName = "Abathur, level 20")]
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
    [TestMethod]
    [DataRow(5.8853, 0.04, 10, 8.69, DisplayName = "Diablo, level 10")]
    [DataRow(5.8853, 0.04, 20, 12.85, DisplayName = "Diablo, level 20")]
    [DataRow(5.8853, 0.04, 30, 19.01, DisplayName = "Diablo, level 30")]
    [DataRow(4.94, 0.04, 1, 5.13, DisplayName = "Gazlowe, level 1")]
    [DataRow(4.94, 0.04, 15, 8.85, DisplayName = "Gazlowe, level 15")]
    [DataRow(4.94, 0.04, 30, 15.92, DisplayName = "Gazlowe, level 30")]
    [DataRow(-225d / 17, 0.04, 1, -13.76, DisplayName = "Abathur's Locust, level 1")]
    [DataRow(-225d / 17, 0.04, 5, -16.09, DisplayName = "Abathur's Locust, level 5")]
    [DataRow(-225d / 17, 0.04, 10, -19.58, DisplayName = "Abathur's Locust, level 10")]
    [DataRow(-225d / 17, 0.04, 15, -23.81, DisplayName = "Abathur's Locust, level 15")]
    [DataRow(-225d / 17, 0.04, 20, -28.97, DisplayName = "Abathur's Locust, level 20")]
    [DataRow(-225d / 17, 0.04, 25, -35.24, DisplayName = "Abathur's Locust, level 25")]
    [DataRow(-225d / 17, 0.04, 30, -42.88, DisplayName = "Abathur's Locust, level 30")]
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
    [DataRow(4.4882, 0.045, 1, 4.69, DisplayName = "The Butcher, level 1")]
    [DataRow(4.4882, 0.045, 10, 6.95, DisplayName = "The Butcher, level 10")]
    [DataRow(4.4882, 0.045, 20, 10.76, DisplayName = "The Butcher, level 20")]
    [DataRow(4.4882, 0.045, 30, 16.68, DisplayName = "The Butcher, level 30")]
    [DataRow(6.1445, 0.045, 1, 6.42, DisplayName = "Cho, level 1")]
    [DataRow(6.1445, 0.045, 10, 9.51, DisplayName = "Cho, level 10")]
    [DataRow(6.1445, 0.045, 20, 14.74, DisplayName = "Cho, level 20")]
    [DataRow(6.1445, 0.045, 30, 22.86, DisplayName = "Cho, level 30")]
    [DataRow(5.7304, 0.04, 1, 5.96, DisplayName = "Arthas, level 1")]
    [DataRow(5.7304, 0.04, 10, 8.47, DisplayName = "Arthas, level 10")]
    [DataRow(5.7304, 0.04, 20, 12.52, DisplayName = "Arthas, level 20")]
    [DataRow(5.7304, 0.04, 30, 18.52, DisplayName = "Arthas, level 30")]
    [DataRow(5.7617, 0.04, 1, 5.99, DisplayName = "Muradin, level 1")]
    [DataRow(5.7617, 0.04, 10, 8.51, DisplayName = "Muradin, level 10")]
    [DataRow(5.7617, 0.04, 20, 12.58, DisplayName = "Muradin, level 20")]
    [DataRow(5.7617, 0.04, 30, 18.61, DisplayName = "Muradin, level 30")]
    [DataRow(9.2705, 0.04, 1, 9.64, DisplayName = "Alexstrasza, level 1")]
    [DataRow(9.2705, 0.04, 10, 13.7, DisplayName = "Alexstrasza, level 10")]
    [DataRow(9.2705, 0.04, 20, 20.27, DisplayName = "Alexstrasza, level 20")]
    [DataRow(9.2705, 0.04, 30, 29.98, DisplayName = "Alexstrasza, level 30")]
    [DataRow(3d, 0.04, 1, 3.12, DisplayName = "Lúcio, level 1")]
    [DataRow(3d, 0.04, 10, 4.41, DisplayName = "Lúcio, level 10")]
    [DataRow(3d, 0.04, 20, 6.51, DisplayName = "Lúcio, level 20")]
    [DataRow(3d, 0.04, 30, 9.62, DisplayName = "Lúcio, level 30")]
    [DataRow(1.4257, 0.04, 1, 1.48, DisplayName = "Abathur, level 1")]
    [DataRow(1.4257, 0.04, 10, 2.09, DisplayName = "Abathur, level 10")]
    [DataRow(1.4257, 0.04, 20, 3.09, DisplayName = "Abathur, level 20")]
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
    [DataRow(760d, 0.04, 10, 1125d, DisplayName = "Fenix, level 10")]
    [DataRow(760d, 0.04, 20, 1666d, DisplayName = "Fenix, level 20")]
    [DataRow(760d, 0.04, 30, 2467d, DisplayName = "Fenix, level 30")]
    public void Shields_InGameReading_MatchesTheGame(double baseShields, double scaling, int level, double shown)
    {
        // act
        double value = LevelScalingReference.Shields(baseShields, scaling, level);

        // assert
        value.Should().Be(shown);
    }
}
