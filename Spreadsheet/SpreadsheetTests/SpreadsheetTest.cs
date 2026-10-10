// <authors> Zhifang Xiao
// </authors>
// <date> 2026.10.02
// </date>

namespace SpreadsheetTests;

using Spreadsheets;
using Formula;

/// <summary>
/// This class contains tests for Spreadsheet.
/// </summary>
[TestClass]
public sealed class SpreadsheetTest
{
    [TestMethod]
    public void GetNamesOfAllNonemptyCells_NewSpreadsheet_ReturnsEmptySet()
    {
        Spreadsheet sheet = new();

        Assert.IsEmpty(sheet.GetNamesOfAllNonemptyCells());
    }

    [TestMethod]
    public void GetNamesOfAllNonemptyCells_LowercaseInput_ReturnsUppercaseName()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("a1", "2");

        Assert.IsTrue(sheet.GetNamesOfAllNonemptyCells().SetEquals(new[] {"A1"}));
    }
    

    [TestMethod]
    public void GetCellContents_UndefinedCell_ReturnsEmptyString()
    {
        Spreadsheet sheet = new();

        Assert.AreEqual("", sheet.GetCellContents("A1"));
    }

    [TestMethod]
    public void GetCellContents_DefinedCell_ReturnsCorrectContent()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "hello");

        Assert.AreEqual("hello", sheet.GetCellContents("a1"));
    }

    [TestMethod]
    public void GetCellContents_InvalidName_ThrowsInvalidNameException()
    {
        Spreadsheet sheet = new();

        Assert.Throws<InvalidNameException>(() => sheet.GetCellContents("1A"));
    }

    [TestMethod]
    public void GetCellContents_NullName_ThrowsInvalidNameException()
    {
        Spreadsheet sheet = new();

        Assert.Throws<InvalidNameException>(() => sheet.GetCellContents(null!));
    }
    

    [TestMethod]
    public void SetCellContents_Number_StoresContentAndReturnsNormalizedName()
    {
        Spreadsheet sheet = new();

        IList<string> changed = sheet.SetContentsOfCell("a1", "3.5");

        Assert.AreEqual(3.5, sheet.GetCellContents("A1"));
        CollectionAssert.AreEqual(new[] {"A1"}, changed.ToArray());
    }

    [TestMethod]
    public void SetCellContents_NumberInvalidLetterName_ThrowsInvalidNameException()
    {
        Spreadsheet sheet = new();

        Assert.Throws<InvalidNameException>(() => sheet.SetContentsOfCell("Ab", "2"));
    }
    
    [TestMethod]
    public void SetCellContents_NumberInvalidNumberName_ThrowsInvalidNameException()
    {
        Spreadsheet sheet = new();

        Assert.Throws<InvalidNameException>(() => sheet.SetContentsOfCell("11", "2"));
    }
    

    [TestMethod]
    public void SetCellContents_EmptyText_RemovesCell()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "hello");

        IList<string> changed = sheet.SetContentsOfCell("A1", "");

        Assert.AreEqual("", sheet.GetCellContents("A1"));
        Assert.IsEmpty(sheet.GetNamesOfAllNonemptyCells());
        CollectionAssert.AreEqual(new[] {"A1"}, changed.ToArray());
    }

    [TestMethod]
    public void SetCellContents_TextInvalidName_ThrowsInvalidNameException()
    {
        Spreadsheet sheet = new();

        Assert.Throws<InvalidNameException>(() => sheet.SetContentsOfCell("A-1", "hello"));
    }

    
    [TestMethod]
    public void SetCellContents_Formula_StoresFormula()
    {
        Spreadsheet sheet = new();
        
        IList<string> changed = sheet.SetContentsOfCell("A1", "=B1+1");

        Assert.AreEqual(new Formula("B1+1"), sheet.GetCellContents("A1"));
        CollectionAssert.AreEqual(new[] {"A1"}, changed.ToArray());
    }

    [TestMethod]
    public void SetCellContents_FormulaInvalidName_ThrowsInvalidNameException()
    {
        Spreadsheet sheet = new();

        Assert.Throws<InvalidNameException>(() => sheet.SetContentsOfCell("1A", "=B1+1"));
    }

    [TestMethod]
    public void SetCellContents_DirectDependent_ReturnsRecalculationOrder()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("B1", "=A1+1");

        IList<string> changed = sheet.SetContentsOfCell("A1", "4");

        CollectionAssert.AreEqual(new[] {"A1", "B1"}, changed.ToArray());
    }

    [TestMethod]
    public void SetCellContents_ComplexDependencies_ReturnsValidRecalculationOrder()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("B1", "=A1+1");
        sheet.SetContentsOfCell("C1", "=A1+B1");

        IList<string> changed = sheet.SetContentsOfCell("A1", "4");

        CollectionAssert.AreEqual(new[] {"A1", "B1", "C1"}, changed.ToArray());
    }

    [TestMethod]
    public void SetCellContents_RepeatedFormulaVariable_ListsDependentOnce()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("B1", "=A1+A1");

        IList<string> changed = sheet.SetContentsOfCell("A1", "4");

        CollectionAssert.AreEqual(new[] {"A1", "B1"}, changed.ToArray());
    }

    [TestMethod]
    public void SetCellContents_NumberReplacesFormula_RemovesOldDependency()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("B1", "=A1+1");
        sheet.SetContentsOfCell("B1", "7");

        IList<string> changed = sheet.SetContentsOfCell("A1", "4");

        CollectionAssert.AreEqual(new[] {"A1"}, changed.ToArray());
    }

    [TestMethod]
    public void SetCellContents_TextReplacesFormula_RemovesOldDependency()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("B1", "=A1+1");
        sheet.SetContentsOfCell("B1", "text");

        IList<string> changed = sheet.SetContentsOfCell("A1", "4");

        CollectionAssert.AreEqual(new[] {"A1"}, changed.ToArray());
    }

    [TestMethod]
    public void SetCellContents_FormulaReplacesFormula_UsesNewDependencies()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("B1", "=A1+1");
        sheet.SetContentsOfCell("B1", "=C1+1");

        CollectionAssert.AreEqual(new[] {"A1"}, sheet.SetContentsOfCell("A1", "4").ToArray());

        CollectionAssert.AreEqual(new[] {"C1", "B1"}, sheet.SetContentsOfCell("C1", "5").ToArray());
    }

    [TestMethod]
    public void SetCellContents_SelfReference_ThrowsCircularExceptionAndLeavesCellEmpty()
    {
        Spreadsheet sheet = new();

        Assert.Throws<CircularException>(() => sheet.SetContentsOfCell("A1", "=A1+1"));

        Assert.AreEqual("", sheet.GetCellContents("A1"));
        Assert.IsEmpty(sheet.GetNamesOfAllNonemptyCells());
    }

    [TestMethod]
    public void SetCellContents_IndirectCycle_ThrowsCircularExceptionAndRestoresOldState()
    {
        Spreadsheet sheet = new();
        Formula oldFormula = new("C1+1");
        sheet.SetContentsOfCell("B1", "=C1+1");
        sheet.SetContentsOfCell("A1", "=B1+1");

        Assert.Throws<CircularException>(() => sheet.SetContentsOfCell("B1", "=A1+1"));

        Assert.AreEqual(oldFormula, sheet.GetCellContents("B1"));
        CollectionAssert.AreEqual(new[] {"C1", "B1", "A1"}, sheet.SetContentsOfCell("C1", "3").ToArray());
    }
}