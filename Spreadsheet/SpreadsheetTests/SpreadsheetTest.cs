// <authors> Zhifang Xiao
// </authors>
// <date> 2026.10.09
// </date>

namespace SpreadsheetTests;

using Spreadsheets;
using Formula;
using System.Text.Json;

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

        Assert.IsTrue(sheet.GetNamesOfAllNonemptyCells().SetEquals(new[] { "A1" }));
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
        CollectionAssert.AreEqual(new[] { "A1" }, changed.ToArray());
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
        CollectionAssert.AreEqual(new[] { "A1" }, changed.ToArray());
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
        CollectionAssert.AreEqual(new[] { "A1" }, changed.ToArray());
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

        CollectionAssert.AreEqual(new[] { "A1", "B1" }, changed.ToArray());
    }

    [TestMethod]
    public void SetCellContents_ComplexDependencies_ReturnsValidRecalculationOrder()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("B1", "=A1+1");
        sheet.SetContentsOfCell("C1", "=A1+B1");

        IList<string> changed = sheet.SetContentsOfCell("A1", "4");

        CollectionAssert.AreEqual(new[] { "A1", "B1", "C1" }, changed.ToArray());
    }

    [TestMethod]
    public void SetCellContents_RepeatedFormulaVariable_ListsDependentOnce()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("B1", "=A1+A1");

        IList<string> changed = sheet.SetContentsOfCell("A1", "4");

        CollectionAssert.AreEqual(new[] { "A1", "B1" }, changed.ToArray());
    }

    [TestMethod]
    public void SetCellContents_NumberReplacesFormula_RemovesOldDependency()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("B1", "=A1+1");
        sheet.SetContentsOfCell("B1", "7");

        IList<string> changed = sheet.SetContentsOfCell("A1", "4");

        CollectionAssert.AreEqual(new[] { "A1" }, changed.ToArray());
    }

    [TestMethod]
    public void SetCellContents_TextReplacesFormula_RemovesOldDependency()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("B1", "=A1+1");
        sheet.SetContentsOfCell("B1", "text");

        IList<string> changed = sheet.SetContentsOfCell("A1", "4");

        CollectionAssert.AreEqual(new[] { "A1" }, changed.ToArray());
    }

    [TestMethod]
    public void SetCellContents_FormulaReplacesFormula_UsesNewDependencies()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("B1", "=A1+1");
        sheet.SetContentsOfCell("B1", "=C1+1");

        CollectionAssert.AreEqual(new[] { "A1" }, sheet.SetContentsOfCell("A1", "4").ToArray());

        CollectionAssert.AreEqual(new[] { "C1", "B1" }, sheet.SetContentsOfCell("C1", "5").ToArray());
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
        CollectionAssert.AreEqual(new[] { "C1", "B1", "A1" }, sheet.SetContentsOfCell("C1", "3").ToArray());
    }

    /// <summary>
    /// Generates a unique file name for testing.
    /// </summary>
    /// <returns>A filename</returns>
    private static string NewFileName() => $"testing{Guid.NewGuid():N}.json";

    [TestMethod]
    public void SpreadsheetConstructor_NoArguments_CreatesEmptyUnchangedSpreadsheet()
    {
        Spreadsheet sheet = new();

        Assert.IsFalse(sheet.Changed);
        Assert.AreEqual("", sheet.GetCellValue("A1"));
        Assert.AreEqual("", sheet["A1"]);
    }

    [TestMethod]
    public void Indexer_ExistingCell_ReturnsCellValue()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("a1", "5");

        Assert.AreEqual(5.0, sheet["A1"]);
        Assert.AreEqual(sheet.GetCellValue("a1"), sheet["a1"]);
    }

    [TestMethod]
    public void Indexer_InvalidName_ThrowsInvalidNameException()
    {
        Spreadsheet sheet = new();

        Assert.Throws<InvalidNameException>(() => sheet["1A"]);
    }

    [TestMethod]
    public void GetCellValue_InvalidName_ThrowsInvalidNameException()
    {
        Spreadsheet sheet = new();

        Assert.Throws<InvalidNameException>(() => sheet.GetCellValue("1A"));
    }

    [TestMethod]
    public void GetCellValue_NullName_ThrowsInvalidNameException()
    {
        Spreadsheet sheet = new();

        Assert.Throws<InvalidNameException>(() => sheet.GetCellValue(null!));
    }

    [TestMethod]
    public void SetContentsOfCell_NumberString_StoresNumberAndValue()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("a1", "42");

        Assert.AreEqual(42.0, sheet.GetCellContents("A1"));
        Assert.AreEqual(42.0, sheet.GetCellValue("a1"));
    }

    [TestMethod]
    public void SetContentsOfCell_TextString_StoresTextAndValue()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("B1", "hello");

        Assert.AreEqual("hello", sheet.GetCellContents("B1"));
        Assert.AreEqual("hello", sheet.GetCellValue("B1"));
    }

    [TestMethod]
    public void SetContentsOfCell_FormulaString_StoresFormulaAndValue()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "42");
        sheet.SetContentsOfCell("C1", "=A1+1");

        Assert.AreEqual(new Formula("A1+1"), sheet.GetCellContents("C1"));
        Assert.AreEqual(43.0, sheet.GetCellValue("C1"));
    }

    [TestMethod]
    public void GetCellValue_UpdatedDependee_RecalculatesDependents()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "1");
        sheet.SetContentsOfCell("B1", "=A1+1");
        sheet.SetContentsOfCell("C1", "=B1*2");

        Assert.AreEqual(4.0, sheet.GetCellValue("C1"));

        sheet.SetContentsOfCell("A1", "3");

        Assert.AreEqual(4.0, sheet.GetCellValue("B1"));
        Assert.AreEqual(8.0, sheet.GetCellValue("C1"));
    }

    [TestMethod]
    public void GetCellValue_DependencyAddedThenCleared_UpdatesFormulaResult()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("B1", "=A1+1");

        Assert.IsInstanceOfType<FormulaError>(sheet.GetCellValue("B1"));

        sheet.SetContentsOfCell("A1", "2");
        Assert.AreEqual(3.0, sheet.GetCellValue("B1"));

        sheet.SetContentsOfCell("A1", "");

        Assert.AreEqual("", sheet.GetCellValue("A1"));
        Assert.IsInstanceOfType<FormulaError>(sheet.GetCellValue("B1"));
    }

    [TestMethod]
    public void GetCellValue_TextDependencyChangedToNumber_RecoversFromFormulaError()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "hello");
        sheet.SetContentsOfCell("B1", "=A1+1");

        Assert.IsInstanceOfType<FormulaError>(sheet.GetCellValue("B1"));

        sheet.SetContentsOfCell("A1", "4");

        Assert.AreEqual(5.0, sheet.GetCellValue("B1"));
    }

    [TestMethod]
    public void GetCellValue_DividedByZeroChangedToNumber_RecalculatesDependentValues()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "0");
        sheet.SetContentsOfCell("B1", "=1/A1");
        sheet.SetContentsOfCell("C1", "=B1+1");

        Assert.IsInstanceOfType<FormulaError>(sheet.GetCellValue("B1"));
        Assert.IsInstanceOfType<FormulaError>(sheet.GetCellValue("C1"));

        sheet.SetContentsOfCell("A1", "2");

        Assert.AreEqual(0.5, sheet.GetCellValue("B1"));
        Assert.AreEqual(1.5, sheet.GetCellValue("C1"));
    }

    [TestMethod]
    public void SetContentsOfCell_InvalidFormula_ThrowsWithoutChangingSpreadsheet()
    {
        Spreadsheet sheet = new();

        Assert.Throws<FormulaFormatException>(() => sheet.SetContentsOfCell("A1", "=1+"));

        Assert.AreEqual("", sheet.GetCellContents("A1"));
        Assert.IsFalse(sheet.Changed);
    }

    [TestMethod]
    public void SetContentsOfCell_InvalidName_ThrowsWithoutChangingSpreadsheet()
    {
        Spreadsheet sheet = new();

        Assert.Throws<InvalidNameException>(() => sheet.SetContentsOfCell("1A", "5"));

        Assert.IsFalse(sheet.Changed);
        Assert.IsEmpty(sheet.GetNamesOfAllNonemptyCells());
    }

    [TestMethod]
    public void SetContentsOfCell_CircularFormula_ThrowsAndReturnPreviousState()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "1");
        sheet.SetContentsOfCell("B1", "=A1+1");

        Assert.Throws<CircularException>(() => sheet.SetContentsOfCell("A1", "=B1+1"));

        Assert.AreEqual(1.0, sheet.GetCellContents("A1"));
        Assert.AreEqual(1.0, sheet.GetCellValue("A1"));
        Assert.AreEqual(2.0, sheet.GetCellValue("B1"));
    }

    [TestMethod]
    public void Changed_EditSaveAndEditAgain_TracksModificationState()
    {
        string file = NewFileName();

        try
        {
            Spreadsheet sheet = new();
            Assert.IsFalse(sheet.Changed);

            sheet.SetContentsOfCell("A1", "1");
            Assert.IsTrue(sheet.Changed);

            sheet.Save(file);
            Assert.IsFalse(sheet.Changed);

            sheet.SetContentsOfCell("A1", "2");
            Assert.IsTrue(sheet.Changed);
        }
        finally
        {
            File.Delete(file);
        }
    }

    [TestMethod]
    public void Save_EmptySpreadsheet_WritesEmptyCellsObject()
    {
        string file = NewFileName();

        try
        {
            Spreadsheet sheet = new();
            sheet.Save(file);

            JsonDocument document = JsonDocument.Parse(File.ReadAllText(file));

            JsonElement cells = document.RootElement.GetProperty("Cells");

            Assert.AreEqual(JsonValueKind.Object, cells.ValueKind);
            Assert.IsFalse(cells.EnumerateObject().Any());
            Assert.IsFalse(sheet.Changed);
        }
        finally
        {
            File.Delete(file);
        }
    }

    [TestMethod]
    public void Save_MixedCellContents_WritesExpectedStringForms()
    {
        string file = NewFileName();

        try
        {
            Spreadsheet sheet = new();
            sheet.SetContentsOfCell("A1", "5");
            sheet.SetContentsOfCell("B3", "=A1+2");
            sheet.SetContentsOfCell("C4", "hello");
            sheet.Save(file);

            JsonDocument document = JsonDocument.Parse(File.ReadAllText(file));

            JsonElement cells = document.RootElement.GetProperty("Cells");

            Assert.AreEqual(3, cells.EnumerateObject().Count());
            Assert.AreEqual("5", cells.GetProperty("A1").GetProperty("StringForm").GetString());
            Assert.AreEqual("=A1+2", cells.GetProperty("B3").GetProperty("StringForm").GetString());
            Assert.AreEqual("hello", cells.GetProperty("C4").GetProperty("StringForm").GetString());
            Assert.IsFalse(sheet.Changed);
        }
        finally
        {
            File.Delete(file);
        }
    }

    [TestMethod]
    public void Save_ExistingFile_Overwrites()
    {
        string file = NewFileName();

        try
        {
            File.WriteAllText(file, "old contents");

            Spreadsheet sheet = new();
            sheet.SetContentsOfCell("A1", "3");
            sheet.Save(file);

            JsonDocument document = JsonDocument.Parse(File.ReadAllText(file));

            Assert.AreEqual("3",
                document.RootElement.GetProperty("Cells").GetProperty("A1").GetProperty("StringForm").GetString());
        }
        finally
        {
            File.Delete(file);
        }
    }

    [TestMethod]
    public void Save_InvalidPath_ThrowsReadWriteException()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "1");

        string badPath = "/bad/path.json";

        Assert.Throws<SpreadsheetReadWriteException>(() => sheet.Save(badPath));

        Assert.IsTrue(sheet.Changed);
    }

    [TestMethod]
    public void SpreadsheetConstructor_SavedFile_RestoresContentsValuesAndChangeState()
    {
        string file = NewFileName();

        try
        {
            Spreadsheet original = new();
            original.SetContentsOfCell("A1", "5");
            original.SetContentsOfCell("B3", "=A1+2");
            original.SetContentsOfCell("C4", "hello");
            original.Save(file);

            Spreadsheet loaded = new(file);

            Assert.AreEqual(5.0, loaded.GetCellContents("A1"));
            Assert.AreEqual(new Formula("A1+2"), loaded.GetCellContents("B3"));
            Assert.AreEqual("hello", loaded.GetCellContents("C4"));
            Assert.AreEqual(7.0, loaded.GetCellValue("B3"));
            Assert.HasCount(3, loaded.GetNamesOfAllNonemptyCells());
            Assert.IsFalse(loaded.Changed);

            loaded.SetContentsOfCell("A1", "6");

            Assert.AreEqual(8.0, loaded.GetCellValue("B3"));
            Assert.IsTrue(loaded.Changed);
        }
        finally
        {
            File.Delete(file);
        }
    }

    [TestMethod]
    public void SpreadsheetConstructor_FormulaBeforeDependency_CalculatesFormulaValue()
    {
        string file = NewFileName();

        try
        {
            File.WriteAllText(file,
                "{\"Cells\":{\"B1\":{\"StringForm\":\"=A1+2\"}," + "\"A1\":{\"StringForm\":\"5\"}}}");

            Spreadsheet loaded = new(file);

            Assert.AreEqual(7.0, loaded.GetCellValue("B1"));
            Assert.IsFalse(loaded.Changed);
        }
        finally
        {
            File.Delete(file);
        }
    }

    [TestMethod]
    public void SpreadsheetConstructor_EmptyCells_CreatesEmptyUnchangedSpreadsheet()
    {
        string file = NewFileName();

        try
        {
            File.WriteAllText(file, "{\"Cells\":{}}");

            Spreadsheet loaded = new(file);

            Assert.IsEmpty(loaded.GetNamesOfAllNonemptyCells());
            Assert.AreEqual("", loaded.GetCellValue("A1"));
            Assert.IsFalse(loaded.Changed);
        }
        finally
        {
            File.Delete(file);
        }
    }

    /// <summary>
    /// Writes invalid spreadsheet data into a file,
    /// checks that loading it throws SpreadsheetReadWriteException, and deletes the file.
    /// </summary>
    /// <param name="json">The invalid data to write.</param>
    private static void AssertInvalidSavedFileThrows(string json)
    {
        string file = NewFileName();

        try
        {
            File.WriteAllText(file, json);

            Assert.Throws<SpreadsheetReadWriteException>(() => new Spreadsheet(file));
        }
        finally
        {
            File.Delete(file);
        }
    }

    [TestMethod]
    public void SpreadsheetConstructor_MalformedJson_ThrowsReadWriteException()
    {
        AssertInvalidSavedFileThrows("not JSON");
    }

    [TestMethod]
    public void SpreadsheetConstructor_ArrayRoot_ThrowsReadWriteException()
    {
        AssertInvalidSavedFileThrows("[]");
    }

    [TestMethod]
    public void SpreadsheetConstructor_MissingCellsProperty_ThrowsReadWriteException()
    {
        AssertInvalidSavedFileThrows("{}");
    }

    [TestMethod]
    public void SpreadsheetConstructor_CellsArray_ThrowsReadWriteException()
    {
        AssertInvalidSavedFileThrows("{\"Cells\":[]}");
    }

    [TestMethod]
    public void SpreadsheetConstructor_CellNotObject_ThrowsReadWriteException()
    {
        AssertInvalidSavedFileThrows("{\"Cells\":{\"A1\":3}}");
    }

    [TestMethod]
    public void SpreadsheetConstructor_MissingStringForm_ThrowsReadWriteException()
    {
        AssertInvalidSavedFileThrows("{\"Cells\":{\"A1\":{}}}");
    }

    [TestMethod]
    public void SpreadsheetConstructor_NumberStringForm_ThrowsReadWriteException()
    {
        AssertInvalidSavedFileThrows("{\"Cells\":{\"A1\":{\"StringForm\":7}}}");
    }

    [TestMethod]
    public void SpreadsheetConstructor_InvalidCellName_ThrowsReadWriteException()
    {
        AssertInvalidSavedFileThrows("{\"Cells\":{\"1A\":{\"StringForm\":\"x\"}}}");
    }

    [TestMethod]
    public void SpreadsheetConstructor_InvalidFormula_ThrowsReadWriteException()
    {
        AssertInvalidSavedFileThrows("{\"Cells\":{\"A1\":{\"StringForm\":\"=1+\"}}}");
    }

    [TestMethod]
    public void SpreadsheetConstructor_CircularFormula_ThrowsReadWriteException()
    {
        AssertInvalidSavedFileThrows("{\"Cells\":{\"A1\":{\"StringForm\":\"=A1+1\"}}}");
    }

    [TestMethod]
    public void SpreadsheetConstructor_MissingFile_ThrowsReadWriteException()
    {
        string file = "missing.json";

        Assert.Throws<SpreadsheetReadWriteException>(() => new Spreadsheet(file));
    }

    [TestMethod]
    public void StressTestGetCellValue_ThousandCellDependencyChain_ReturnsLastCellValue()
    {
        const int length = 1000;
        Spreadsheet sheet = new();

        for (int i = length; i >= 2; i--)
        {
            sheet.SetContentsOfCell(
                $"A{i}",
                $"=A{i - 1}+1");
        }

        sheet.SetContentsOfCell("A1", "1");

        Assert.AreEqual((double)length, sheet.GetCellValue($"A{length}"));
    }
}