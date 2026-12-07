namespace Heroes.StormData.StormMath.Tests;

[TestClass]
public sealed class StormFormulaTermTests
{
    [TestMethod]
    public void Constructor_HasValueAndText_SetsValueAndText()
    {
        // act
        StormFormulaTerm term = new(1488, "(scaled(31,0.0400390625)*48)");

        // assert
        term.Value.Should().Be(1488);
        term.Text.Should().Be("(scaled(31,0.0400390625)*48)");
    }

    [TestMethod]
    [DataRow(1488, "1488")]
    [DataRow(0, "0")]
    [DataRow(-3, "-3")]
    [DataRow(-0.5, "-0.5")]
    [DataRow(2.4936, "2.4936")]
    [DataRow(33.3333333, "33.333333")] // normalized to 6 decimal places
    [DataRow(-0.0000001, "0")] // rounds to -0, which is written as 0
    public void FromNumber_HasNumber_TextIsTheNumber(double number, string expectedText)
    {
        // act
        StormFormulaTerm term = StormFormulaTerm.FromNumber(number);

        // assert
        term.Value.Should().Be(number);
        term.Text.Should().Be(expectedText);
    }

    [TestMethod]
    [DataRow(31, 0.04, "scaled(31,0.0400390625)")] // the scaling is written as the value the game stores
    [DataRow(31, 0.0400390625, "scaled(31,0.0400390625)")] // already the stored value
    [DataRow(-20, 0.05, "scaled(-20,0.050048828125)")]
    [DataRow(0.5, 0.035, "scaled(0.5,0.034912109375)")]
    [DataRow(55.3, 0.04, "scaled(55.3,0.0400390625)")]
    [DataRow(3.75, 0.045, "scaled(3.75,0.044921875)")]
    [DataRow(33.3333333, 0.5, "scaled(33.333333,0.5)")] // the number is normalized to 6 decimal places
    public void FromScaledNumber_HasNumberAndScaling_TextIsScaledFunction(double number, double scaling, string expectedText)
    {
        // act
        StormFormulaTerm term = StormFormulaTerm.FromScaledNumber(number, scaling);

        // assert
        term.Value.Should().Be(number);
        term.Text.Should().Be(expectedText);
    }

    [TestMethod]
    public void FromNumber_CurrentCultureUsesCommaDecimalSeparator_TextUsesInvariantCulture()
    {
        // arrange
        CultureInfo originalCulture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

        try
        {
            // act
            StormFormulaTerm number = StormFormulaTerm.FromNumber(2.4936);
            StormFormulaTerm scaledNumber = StormFormulaTerm.FromScaledNumber(0.5, 0.035);

            // assert
            number.Text.Should().Be("2.4936");
            scaledNumber.Text.Should().Be("scaled(0.5,0.034912109375)");
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [TestMethod]
    [DataRow('+', 10, "10", 4, "4", 14, "(10+4)")]
    [DataRow('-', 10, "10", 4, "4", 6, "(10-4)")] // a is before the operator, b after
    [DataRow('*', 10, "10", 4, "4", 40, "(10*4)")]
    [DataRow('/', 10, "10", 4, "4", 2.5, "(10/4)")]
    [DataRow('*', 31, "scaled(31,0.0400390625)", 48, "48", 1488, "(scaled(31,0.0400390625)*48)")]
    [DataRow('*', 3, "(1+2)", 4, "4", 12, "((1+2)*4)")] // a term that is already an operation keeps its parentheses
    [DataRow('*', 5, "5", 0, "0", 0, "(5*0)")] // only a division by 0 is skipped
    public void Apply_HasOperator_WritesTheOperationInParentheses(char op, double aValue, string aText, double bValue, string bText, double expectedValue, string expectedText)
    {
        // arrange
        StormFormulaTerm a = new(aValue, aText);
        StormFormulaTerm b = new(bValue, bText);

        // act
        StormFormulaTerm result = StormFormulaTerm.Apply(op, b, a);

        // assert
        result.Value.Should().Be(expectedValue);
        result.Text.Should().Be(expectedText);
    }

    [TestMethod]
    [DataRow('+', 5, "scaled(5,0.0400390625)", -3, "-3", 2, "(scaled(5,0.0400390625)+(-3))")]
    [DataRow('-', 5, "scaled(5,0.0400390625)", -3, "-3", 8, "(scaled(5,0.0400390625)-(-3))")]
    [DataRow('*', 5, "5", -3, "-(1+2)", -15, "(5*(-(1+2)))")] // a negated operation
    [DataRow('*', 5, "5", -20, "-scaled(20,0.050048828125)", -100, "(5*(-scaled(20,0.050048828125)))")] // a negated scaled number
    [DataRow('+', -3, "-3", 5, "5", 2, "(-3+5)")] // a negative term before the operator doesn't need parentheses
    public void Apply_TermAfterOperatorIsNegative_PutsItInParentheses(char op, double aValue, string aText, double bValue, string bText, double expectedValue, string expectedText)
    {
        // arrange
        StormFormulaTerm a = new(aValue, aText);
        StormFormulaTerm b = new(bValue, bText);

        // act
        StormFormulaTerm result = StormFormulaTerm.Apply(op, b, a);

        // assert
        result.Value.Should().Be(expectedValue);
        result.Text.Should().Be(expectedText);
    }

    [TestMethod]
    [DataRow(0.0, "0")]
    [DataRow(-0.0, "-0")]
    [DataRow(0.0, "scaled(0,0.0400390625)")] // the value decides, not the text
    public void Apply_DivideByZero_ReturnsTheTermBeforeTheOperator(double bValue, string bText)
    {
        // arrange
        StormFormulaTerm a = StormFormulaTerm.FromScaledNumber(5, 0.04);
        StormFormulaTerm b = new(bValue, bText);

        // act
        StormFormulaTerm result = StormFormulaTerm.Apply('/', b, a);

        // assert
        result.Value.Should().Be(5);
        result.Text.Should().Be("scaled(5,0.0400390625)");
    }

    [TestMethod]
    public void Apply_NestedOperations_WritesEachOperationInParentheses()
    {
        // arrange
        StormFormulaTerm one = StormFormulaTerm.FromNumber(1);
        StormFormulaTerm two = StormFormulaTerm.FromNumber(2);
        StormFormulaTerm three = StormFormulaTerm.FromNumber(3);

        // act
        StormFormulaTerm result = StormFormulaTerm.Apply('*', three, StormFormulaTerm.Apply('+', two, one));

        // assert
        result.Value.Should().Be(9);
        result.Text.Should().Be("((1+2)*3)");
    }

    [TestMethod]
    [DataRow(5, "5", -5, "-5")]
    [DataRow(-3, "-3", 3, "3")] // a negative number loses its -
    [DataRow(5, "scaled(5,0.0400390625)", -5, "-scaled(5,0.0400390625)")]
    [DataRow(-5, "-scaled(5,0.0400390625)", 5, "scaled(5,0.0400390625)")]
    [DataRow(3, "(1+2)", -3, "-(1+2)")]
    [DataRow(-3, "-(1+2)", 3, "(1+2)")]
    public void Negate_HasTerm_NegatesValueAndText(double value, string text, double expectedValue, string expectedText)
    {
        // arrange
        StormFormulaTerm term = new(value, text);

        // act
        StormFormulaTerm result = term.Negate();

        // assert
        result.Value.Should().Be(expectedValue);
        result.Text.Should().Be(expectedText);
    }

    [TestMethod]
    public void Negate_NegatedTwice_IsTheOriginalTerm()
    {
        // arrange
        StormFormulaTerm term = StormFormulaTerm.FromScaledNumber(31, 0.04);

        // act
        StormFormulaTerm result = term.Negate().Negate();

        // assert
        result.Value.Should().Be(term.Value);
        result.Text.Should().Be(term.Text);
    }

    [TestMethod]
    [DataRow("(scaled(31,0.0400390625)*48)", "scaled(31,0.0400390625)*48")]
    [DataRow("((1+2)*(3+4))", "(1+2)*(3+4)")]
    [DataRow("(1+2)*(3+4)", "(1+2)*(3+4)")] // the first ( closes before the end
    [DataRow("((1+2))", "(1+2)")] // only one pair is removed
    [DataRow("(-3)", "-3")]
    [DataRow("scaled(31,0.0400390625)", "scaled(31,0.0400390625)")] // doesn't start with (
    [DataRow("-(1+2)", "-(1+2)")]
    [DataRow("(1+2)*3", "(1+2)*3")] // doesn't end with )
    [DataRow("5", "5")]
    [DataRow("()", "")]
    [DataRow("(", "(")]
    [DataRow("", "")]
    public void GetFormula_Formulas_RemovesOnlyParenthesesAroundTheWholeFormula(string text, string expected)
    {
        // act
        string result = StormFormulaTerm.GetFormula(text);

        // assert
        result.Should().Be(expected);
    }
}
