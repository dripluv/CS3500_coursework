// <copyright file="FormulaSyntaxTests.cs" company="UofU-CS3500">
//   Copyright 2024 UofU-CS3500. All rights reserved.
// </copyright>
// <authors> Zhifang Xiao
// </authors>
// <date> 2026.09.011
// </date>

namespace FormulaTests;

using Formula;

[TestClass]
public class FormulaSyntaxTests
{
    // --- Tests for One Token Rule ---

    [TestMethod]
    public void FormulaConstructor_EmptyExpression_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula(string.Empty));
    }

    [TestMethod]
    public void FormulaConstructor_SingleNumber_Valid()
    {
        _ = new Formula("1");
    }
    
    [TestMethod]
    public void FormulaConstructor_WhitespaceOnly_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("   "));
    }

    // --- Tests for Valid Token Rule ---

    [TestMethod]
    public void FormulaConstructor_DecimalNumber_Valid()
    {
        _ = new Formula("3.14+1");
    }

    [TestMethod]
    public void FormulaConstructor_LowercaseScientificNotation_Valid()
    {
        _ = new Formula("2e5+1");
    }
    
    [TestMethod]
    public void FormulaConstructor_ScientificNotationWithPositiveExponent_Valid()
    {
        _ = new Formula("2e+5+1");
    }

    [TestMethod]
    public void FormulaConstructor_UppercaseScientificNotationWithNegativeExponent_Valid()
    {
        _ = new Formula("3.5E-6+1");
    }

    [TestMethod]
    public void FormulaConstructor_AddOperator_Valid()
    {
        _ = new Formula("1+1");
    }

    [TestMethod]
    public void FormulaConstructor_SubtractOperator_Valid()
    {
        _ = new Formula("1-1");
    }

    [TestMethod]
    public void FormulaConstructor_MultiplyOperator_Valid()
    {
        _ = new Formula("1*1");
    }

    [TestMethod]
    public void FormulaConstructor_DivideOperator_Valid()
    {
        _ = new Formula("1/1");
    }

    [TestMethod]
    public void FormulaConstructor_MixedCaseVariable_Valid()
    {
        _ = new Formula("1+AAab123");
    }

    [TestMethod]
    public void FormulaConstructor_SpacesBetweenTokens_Valid()
    {
        _ = new Formula("1 + 1");
    }

    [TestMethod]
    public void FormulaConstructor_InvalidSymbol_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("1@1"));
    }

    [TestMethod]
    public void FormulaConstructor_VariableWithoutDigit_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("1+a"));
    }

    [TestMethod]
    public void FormulaConstructor_NumberBeforeLetters_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("1a"));
    }

    [TestMethod]
    public void FormulaConstructor_LetterAfterVariableDigit_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("1+a1a"));
    }
    
    [TestMethod]
    public void FormulaConstructor_SingleVariable_Valid()
    {
        _ = new Formula("a1");
    }

    [TestMethod]
    public void FormulaConstructor_SpacesBeforeAndAfterNumber_Valid()
    {
        _ = new Formula(" 1 ");
    }

    // --- Tests for Closing Parentheses Rule ---

    [TestMethod]
    public void FormulaConstructor_ClosingParenthesisBeforeOpening_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("1)"));
    }
    
    [TestMethod]
    public void FormulaConstructor_BalancedButInappropriateParenthesis_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("1)+(2"));
    }

    // --- Tests for Balanced Parentheses Rule ---

    [TestMethod]
    public void FormulaConstructor_UnclosedParenthesis_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("(1"));
    }

    [TestMethod]
    public void FormulaConstructor_BalancedParentheses_Valid()
    {
        _ = new Formula("(1)");
    }

    // --- Tests for First Token Rule ---

    [TestMethod]
    public void FormulaConstructor_OperatorAsFirstToken_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("+1"));
    }
    
    [TestMethod]
    public void FormulaConstructor_VariableAsFirstToken_Valid()
    {
        _ = new Formula("a1+1");
    }

    // --- Tests for Last Token Rule ---

    [TestMethod]
    public void FormulaConstructor_OperatorAsLastToken_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("1+"));
    }

    // --- Tests for Parenthesis/Operator Following Rule ---

    [TestMethod]
    public void FormulaConstructor_OperatorAfterOperator_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("1+*1"));
    }
    
    [TestMethod]
    public void FormulaConstructor_VariableAfterOperator_Valid()
    {
        _ = new Formula("1+a1");
    }
    
    [TestMethod]
    public void FormulaConstructor_OpeningParenthesisAfterOperator_Valid()
    {
        _ = new Formula("1+(2)");
    }

    [TestMethod]
    public void FormulaConstructor_ClosingParenthesisAfterOperator_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("(1+)"));
    }

    [TestMethod]
    public void FormulaConstructor_ClosingParenthesisAfterOpeningParenthesis_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("()"));
    }
    
    [TestMethod]
    public void FormulaConstructor_OperatorAfterOpeningParenthesis_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("(+1)"));
    }

    [TestMethod]
    public void FormulaConstructor_VariableAfterOpeningParenthesis_Valid()
    {
        _ = new Formula("(a1)");
    }
    
    [TestMethod]
    public void FormulaConstructor_NestedParentheses_Valid()
    {
        _ = new Formula("((1))");
    }
    
    // --- Tests for Extra Following Rule ---

    [TestMethod]
    public void FormulaConstructor_NumberAfterNumber_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("1 2"));
    }

    [TestMethod]
    public void FormulaConstructor_VariableAfterVariable_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("a1 b2"));
    }

    [TestMethod]
    public void FormulaConstructor_OpeningParenthesisAfterClosingParenthesis_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("(1)(2)"));
    }
    
    [TestMethod]
    public void FormulaConstructor_OperatorAfterClosingParenthesis_Valid()
    {
        _ = new Formula("(1)+2");
    }

    [TestMethod]
    public void FormulaConstructor_VariableAfterNumber_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("1 a1"));
    }

    [TestMethod]
    public void FormulaConstructor_NumberAfterVariable_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("a1 1"));
    }

    [TestMethod]
    public void FormulaConstructor_OpeningParenthesisAfterNumber_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("1(2)"));
    }

    [TestMethod]
    public void FormulaConstructor_OpeningParenthesisAfterVariable_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("a1(2)"));
    }

    [TestMethod]
    public void FormulaConstructor_NumberAfterClosingParenthesis_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("(1)2"));
    }

    [TestMethod]
    public void FormulaConstructor_VariableAfterClosingParenthesis_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("(1)a1"));
    }
    
    // --- Tests for GetVariables ---

    [TestMethod]
    public void FormulaGetVariables_RepeatedMixedCaseVariables_ReturnsCanonicalDistinctSet()
    {
        Formula formula = new("x1+X1*y2-Z3");

        ISet<string> variables = formula.GetVariables();

        CollectionAssert.AreEquivalent(
            new[] { "X1", "Y2", "Z3" },
            variables.ToArray());
    }

    [TestMethod]
    public void FormulaGetVariables_NoVariable_ReturnsEmptySet()
    {
        Formula formula = new("1+2*3");

        ISet<string> variables = formula.GetVariables();

        Assert.IsEmpty(variables);
    }

    // --- Tests for ToString ---

    [TestMethod]
    public void FormulaToString_SpacesCaseAndNumber_ReturnsCanonicalForm()
    {
        Formula formula = new(" x1 + 5.0000 * y2 ");

        Assert.AreEqual("X1+5*Y2", formula.ToString());
    }
}