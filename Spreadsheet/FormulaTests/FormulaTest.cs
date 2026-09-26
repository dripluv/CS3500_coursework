// <copyright file="FormulaSyntaxTests.cs" company="UofU-CS3500">
//   Copyright 2024 UofU-CS3500. All rights reserved.
// </copyright>
// <authors> Zhifang Xiao
// </authors>
// <date> 2026.09.25
// </date>

namespace FormulaTests;

using Formula;

[TestClass]
public class FormulaSyntaxTests
{
    [TestMethod]
    public void FormulaConstructor_NullInput_ThrowsFormulaFormatException()
    {
        Assert.Throws<FormulaFormatException>(() => new Formula(null!));
    }
    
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

    [TestClass]
    public class PS4FormulaTests
    {
        private static double LookupVariable(string name)
        {
            if (name == "A1") return 7;
            if (name == "B2") return 2;
            throw new ArgumentException();
        }

        [TestMethod]
        public void Evaluate_SingleNumber_ReturnsFive()
        {
            Assert.AreEqual(5.0, new Formula("5").Evaluate(LookupVariable));
        }

        [TestMethod]
        public void Evaluate_Addition_ReturnsFive()
        {
            Assert.AreEqual(5.0, new Formula("2+3").Evaluate(LookupVariable));
        }

        [TestMethod]
        public void Evaluate_Subtraction_ReturnsFive()
        {
            Assert.AreEqual(5.0, new Formula("8-3").Evaluate(LookupVariable));
        }

        [TestMethod]
        public void Evaluate_Multiplication_ReturnsSix()
        {
            Assert.AreEqual(6.0, new Formula("2*3").Evaluate(LookupVariable));
        }

        [TestMethod]
        public void Evaluate_Division_ReturnsFour()
        {
            Assert.AreEqual(4.0, new Formula("8/2").Evaluate(LookupVariable));
        }

        [TestMethod]
        public void Evaluate_MultiplicationBeforeAddition_ReturnsSeven()
        {
            Assert.AreEqual(7.0, new Formula("1+2*3").Evaluate(LookupVariable));
        }

        [TestMethod]
        public void Evaluate_ChainedAddition_ReturnsSix()
        {
            Assert.AreEqual(6.0, new Formula("1+2+3").Evaluate(LookupVariable));
        }

        [TestMethod]
        public void Evaluate_ChainedSubtraction_ReturnsFive()
        {
            Assert.AreEqual(5.0, new Formula("10-3-2").Evaluate(LookupVariable));
        }

        [TestMethod]
        public void Evaluate_ParenthesizedAddition_ReturnsThree()
        {
            Assert.AreEqual(3.0, new Formula("(1+2)").Evaluate(LookupVariable));
        }

        [TestMethod]
        public void Evaluate_ParenthesizedSubtraction_ReturnsFive()
        {
            Assert.AreEqual(5.0, new Formula("(7-2)").Evaluate(LookupVariable));
        }

        [TestMethod]
        public void Evaluate_ParenthesizedNumber_ReturnsThree()
        {
            Assert.AreEqual(3.0, new Formula("(3)").Evaluate(LookupVariable));
        }

        [TestMethod]
        public void Evaluate_MultiplicationBeforeParentheses_ReturnsFourteen()
        {
            Assert.AreEqual(14.0, new Formula("2*(3+4)").Evaluate(LookupVariable));
        }

        [TestMethod]
        public void Evaluate_DivisionBeforeParentheses_ReturnsTwo()
        {
            Assert.AreEqual(2.0, new Formula("8/(2+2)").Evaluate(LookupVariable));
        }

        [TestMethod]
        public void Evaluate_KnownVariable_ReturnsSeven()
        {
            Assert.AreEqual(7.0, new Formula("A1").Evaluate(LookupVariable));
        }
        
        [TestMethod]
        public void Evaluate_KnownVariableLowerCase_ReturnsSeven()
        {
            Assert.AreEqual(7.0, new Formula("a1").Evaluate(LookupVariable));
        }
        
        [TestMethod]
        public void Evaluate_AdditionByVariable_ReturnsEight()
        {
            Assert.AreEqual(8.0, new Formula("A1+1").Evaluate(LookupVariable));
        }

        [TestMethod]
        public void Evaluate_MultiplicationByVariable_ReturnsFour()
        {
            Assert.AreEqual(4.0, new Formula("2*B2").Evaluate(LookupVariable));
        }

        [TestMethod]
        public void Evaluate_DivisionByVariable_ReturnsFour()
        {
            Assert.AreEqual(4.0, new Formula("8/B2").Evaluate(LookupVariable));
        }

        [TestMethod]
        public void Evaluate_UnknownVariable_ReturnsFormulaError()
        {
            object result = new Formula("2+Z9").Evaluate(LookupVariable);
            Assert.IsTrue(result is FormulaError);
        }

        [TestMethod]
        public void Evaluate_DivisionByZero_ReturnsFormulaError()
        {
            object result = new Formula("1/0").Evaluate(LookupVariable);
            Assert.IsTrue(result is FormulaError);
        }

        [TestMethod]
        public void Evaluate_ParenthesisDivisionByZero_ReturnsFormulaError()
        {
            object result = new Formula("8/(2-2)").Evaluate(LookupVariable);
            Assert.IsTrue(result is FormulaError);
        }

        [TestMethod]
        public void Equals_EquivalentFormulas_ReturnsTrue()
        {
            Formula first = new Formula("x1+5.0");
            Formula second = new Formula("X1+5");
            Assert.IsTrue(first.Equals(second));
        }

        [TestMethod]
        public void Equals_DifferentFormulas_ReturnsFalse()
        {
            Formula first = new Formula("X1+5");
            Formula second = new Formula("X1+6");
            Assert.IsFalse(first.Equals(second));
        }

        [TestMethod]
        public void Equals_NullArgument_ReturnsFalse()
        {
            Formula formula = new Formula("X1+5");
            Assert.IsFalse(formula.Equals(null));
        }

        [TestMethod]
        public void EqualityOperator_EquivalentFormulas_ReturnsTrue()
        {
            Formula first = new Formula("x1+5.0");
            Formula second = new Formula("X1+5");
            Assert.IsTrue(first == second);
        }

        [TestMethod]
        public void EqualityOperator_DifferentFormulas_ReturnsFalse()
        {
            Formula first = new Formula("X1+5");
            Formula second = new Formula("X1+6");
            Assert.IsFalse(first == second);
        }

        [TestMethod]
        public void InequalityOperator_EquivalentFormulas_ReturnsFalse()
        {
            Formula first = new Formula("x1+5.0");
            Formula second = new Formula("X1+5");
            Assert.IsFalse(first != second);
        }

        [TestMethod]
        public void InequalityOperator_DifferentFormulas_ReturnsTrue()
        {
            Formula first = new Formula("X1+5");
            Formula second = new Formula("X1+6");
            Assert.IsTrue(first != second);
        }

        [TestMethod]
        public void GetHashCode_EquivalentFormulas_ReturnsSameHashCode()
        {
            Formula first = new Formula("x1+5.0");
            Formula second = new Formula("X1+5");
            Assert.AreEqual(first.GetHashCode(), second.GetHashCode());
        }
    }
}