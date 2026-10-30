// <copyright file="Spreadsheet.cs" company="UofU-CS3500">
// Copyright (c) 2024 UofU-CS3500. All rights reserved.
// </copyright>

// Written by Joe Zachary for CS 3500, September 2013
// Update by Profs Kopta, de St. Germain, Martin, Fall 2021, Fall 2024, Fall 2025
//     - Updated return types
//     - Updated documentation

// Edited by Zhifang Xiao
// Date: 2026.10.29

using System.Text.RegularExpressions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Spreadsheets;

using Formula;
using DependencyGraph;

/// <summary>
///   <para>
///     Thrown to indicate that a change to a cell will cause a circular dependency.
///   </para>
/// </summary>
public class CircularException : Exception
{ 
    public CircularException()
        : base("Circular dependency detected.")
    {
    }
}

/// <summary>
///   <para>
///     Thrown to indicate that a name parameter was invalid.
///   </para>
/// </summary>
public class InvalidNameException : Exception
{ 
    public InvalidNameException()
        : base("Invalid cell name.")
    {
    }
}

/// <summary>
/// <para>
///   Thrown to indicate that a read or write attempt has failed with
///   an expected error message informing the user of what went wrong.
/// </para>
/// </summary>
public class SpreadsheetReadWriteException : Exception
{
    /// <summary>
    ///   <para>
    ///     Creates the exception with a message defining what went wrong.
    ///   </para>
    /// </summary>
    /// <param name="msg"> An informative message to the user. </param>
    public SpreadsheetReadWriteException(string msg)
        : base(msg)
    {
    }
}

/// <summary>
///   <para>
///     A Spreadsheet object represents the state of a simple spreadsheet.  A
///     spreadsheet represents an infinite number of named cells.
///   </para>
/// <para>
///     Valid Cell Names: A string is a valid cell name if and only if it is one or
///     more letters followed by one or more numbers, e.g., A5, BC27.
/// </para>
/// <para>
///    Cell names are case-insensitive, so "x1" and "X1" are the same cell name.
///    Your code should normalize (uppercased) any stored name but accept either.
/// </para>
/// <para>
///     A spreadsheet represents a cell corresponding to every possible cell name.  (This
///     means that a spreadsheet contains an infinite number of cells.)  In addition to
///     a name, each cell has a contents and a value.  The distinction is important.
/// </para>
/// <para>
///     The <b>contents</b> of a cell can be (1) a string, (2) a double, or (3) a Formula.
///     If the contents of a cell is set to the empty string, the cell is considered empty.
/// </para>
/// <para>
///     By analogy, the contents of a cell in Excel is what is displayed on
///     the editing line when the cell is selected.
/// </para>
/// <para>
///     In a new spreadsheet, the contents of every cell is the empty string. Note:
///     this is by definition (it is IMPLIED, not stored).
/// </para>
/// <para>
///     The <b>value</b> of a cell can be (1) a string, (2) a double, or (3) a FormulaError.
///     (By analogy, the value of an Excel cell is what is displayed in that cell's position
///     in the grid.) We are not concerned with cell values yet, only with their contents,
///     but for context:
/// </para>
/// <list type="number">
///   <item>If a cell's contents is a string, its value is that string.</item>
///   <item>If a cell's contents is a double, its value is that double.</item>
///   <item>
///     <para>
///       If a cell's contents is a Formula, its value is either a double or a FormulaError,
///       as reported by the Evaluate method of the Formula class.  For this assignment,
///       you are not dealing with values yet.
///     </para>
///   </item>
/// </list>
/// <para>
///     Spreadsheets are never allowed to contain a combination of Formulas that establish
///     a circular dependency.  A circular dependency exists when a cell depends on itself,
///     either directly or indirectly.
///     For example, suppose that A1 contains B1*2, B1 contains C1*2, and C1 contains A1*2.
///     A1 depends on B1, which depends on C1, which depends on A1.  That's a circular
///     dependency.
/// </para>
/// </summary>
public class Spreadsheet
{
    /// <summary>
    /// Maps normalized names to non-empty cells.
    /// </summary>
    [JsonInclude]
    [JsonRequired]
    public Dictionary<string, Cell> Cells { get; private set; } = new();

    /// <summary>
    /// Stores each cell's current value using normalized name.
    /// </summary>
    private Dictionary<string, object> _values = new();

    /// <summary>
    /// Tracks dependencies for cells in the spreadsheet.
    /// </summary>
    private DependencyGraph _dependencyGraph = new();

    /// <summary>
    /// Represents one non-empty cell by storing its contents.
    /// </summary>
    public class Cell
    {
        /// <summary>
        /// Gets the string, double, or Formula contents.
        /// </summary>
        [JsonIgnore]
        public object Content { get; private set; } = "";

        /// <summary>
        /// The string representation in JSON of this cell content.
        /// </summary>
        [JsonInclude]
        [JsonRequired]
        public string StringForm { get; private set; } = "";

        /// <summary>
        /// Default constructor for JSON Serialization.
        /// </summary>
        public Cell()
        {
        }

        /// <summary>
        /// Creates a cell with non-empty contents(string, double or formula).
        /// </summary>
        /// <param name="content">The contents to store.</param>
        /// <exception cref="ArgumentException">
        /// Throw if content is invalid.
        /// </exception>
        public Cell(object content)
        {
            if ((content is string s && s != "") || content is double || content is Formula)
            {
                Content = content;

                if (content is Formula formula)
                {
                    StringForm = "=" + formula.ToString();
                }
                else
                {
                    StringForm = content.ToString() ?? "";
                }
            }
            else
            {
                throw new ArgumentException("Invalid cell content");
            }
        }
    }

    /// <summary>
    ///   Provides a copy of the normalized names of all the cells in the spreadsheet
    ///   that contain information (i.e., non-empty cells).
    /// </summary>
    /// <returns>
    ///   A set of the names of all the non-empty cells in the spreadsheet.
    /// </returns>
    public ISet<string> GetNamesOfAllNonemptyCells()
    {
        return new HashSet<string>(Cells.Keys);
    }

    /// <summary>
    /// Validates a cell name and returns its uppercase form.
    /// </summary>
    /// <param name="name">The name to normalize.</param>
    /// <returns>The normalized cell name.</returns>
    /// <exception cref="InvalidNameException">
    /// Throw if the name is invalid.
    /// </exception>
    private static string NormalizeName(string name)
    {
        if (name is null || !Regex.IsMatch(name, @"\A[A-Za-z]+[0-9]+\z"))
        {
            throw new InvalidNameException();
        }

        return name.ToUpperInvariant();
    }

    /// <summary>
    ///   Returns the contents (as opposed to the value) of the named cell.
    /// </summary>
    ///
    /// <exception cref="InvalidNameException">
    ///   Thrown if the name is invalid.
    /// </exception>
    ///
    /// <param name="name">The name of the spreadsheet cell to query. </param>
    /// <returns>
    ///   The contents as either a string, a double, or a Formula.
    ///   See the class header summary.
    /// </returns>
    public object GetCellContents(string name)
    {
        string cellName = NormalizeName(name);

        if (Cells.TryGetValue(cellName, out var cell))
        {
            return cell.Content;
        }

        return "";
    }

    /// <summary>
    ///  Set the contents of the named cell to the given number.
    /// </summary>
    ///
    /// <exception cref="InvalidNameException">
    ///   If the name is invalid, throw an InvalidNameException.
    /// </exception>
    ///
    /// <param name="name"> The name of the cell. </param>
    /// <param name="number"> The new contents of the cell. </param>
    /// <returns>
    ///   <para>
    ///     This method returns an ordered list consisting of the passed in name
    ///     followed by the names of all other cells whose value depends, directly
    ///     or indirectly, on the named cell.
    ///   </para>
    ///   <para>
    ///     The order must correspond to a valid dependency ordering for recomputing
    ///     all the cells, i.e., if you re-evaluate each cell in the order of the list,
    ///     the overall spreadsheet will be correctly updated.
    ///   </para>
    ///   <para>
    ///     For example, if name is A1, B1 contains A1*2, and C1 contains B1+A1, the
    ///     list [A1, B1, C1] is returned, i.e., A1 was changed, so then A1 must be
    ///     evaluated, followed by B1, followed by C1.
    ///   </para>
    /// </returns>
    private IList<string> SetCellContents(string name, double number)
    {
        string cellName = NormalizeName(name);

        _dependencyGraph.ReplaceDependees(cellName, Array.Empty<string>());
        Cells[cellName] = new Cell(number);

        return new List<string>(GetCellsToRecalculate(cellName));
    }

    /// <summary>
    ///   The contents of the named cell becomes the given text.
    /// </summary>
    ///
    /// <exception cref="InvalidNameException">
    ///   If the name is invalid, throw an InvalidNameException.
    /// </exception>
    /// <param name="name"> The name of the cell. </param>
    /// <param name="text"> The new contents of the cell. </param>
    /// <returns>
    ///   The same list as defined in <see cref="SetCellContents(string, double)"/>.
    /// </returns>
    private IList<string> SetCellContents(string name, string text)
    {
        string cellName = NormalizeName(name);

        _dependencyGraph.ReplaceDependees(cellName, Array.Empty<string>());

        if (text == "")
        {
            Cells.Remove(cellName);
        }
        else
        {
            Cells[cellName] = new Cell(text);
        }

        return new List<string>(GetCellsToRecalculate(cellName));
    }

    /// <summary>
    ///   Set the contents of the named cell to the given formula.
    /// </summary>
    /// <exception cref="InvalidNameException">
    ///   If the name is invalid, throw an InvalidNameException.
    /// </exception>
    /// <exception cref="CircularException">
    ///   <para>
    ///     If changing the contents of the named cell to be the formula would
    ///     cause a circular dependency, throw a CircularException, and no
    ///     change is made to the spreadsheet.
    ///   </para>
    /// </exception>
    /// <param name="name"> The name of the cell. </param>
    /// <param name="formula"> The new contents of the cell. </param>
    /// <returns>
    ///   The same list as defined in <see cref="SetCellContents(string, double)"/>.
    /// </returns>
    private IList<string> SetCellContents(string name, Formula formula)
    {
        string cellName = NormalizeName(name);
        Cell newCell = new(formula);

        List<string> oldDependees = new(_dependencyGraph.GetDependees(cellName));

        _dependencyGraph.ReplaceDependees(cellName, formula.GetVariables());

        List<string> cellsToRecalculate;

        try
        {
            cellsToRecalculate = new List<string>(GetCellsToRecalculate(cellName));
        }
        // If circular dependency, restore the changes.
        catch (CircularException)
        {
            _dependencyGraph.ReplaceDependees(cellName, oldDependees);
            throw;
        }

        Cells[cellName] = newCell;

        return cellsToRecalculate;
    }

    /// <summary>
    ///   Returns an enumeration, without duplicates, of the names of all cells whose
    ///   values depend directly on the value of the named cell.
    /// </summary>
    /// <param name="name"> This <b>MUST</b> be a valid name.  </param>
    /// <returns>
    ///   <para>
    ///     Returns an enumeration, without duplicates, of the names of all cells
    ///     that contain formulas containing name.
    ///   </para>
    ///   <para>For example, suppose that: </para>
    ///   <list type="bullet">
    ///      <item>A1 contains 3</item>
    ///      <item>B1 contains the formula A1 * A1</item>
    ///      <item>C1 contains the formula B1 + A1</item>
    ///      <item>D1 contains the formula B1 - C1</item>
    ///   </list>
    ///   <para> The direct dependents of A1 are B1 and C1. </para>
    /// </returns>
    private IEnumerable<string> GetDirectDependents(string name)
    {
        return _dependencyGraph.GetDependents(NormalizeName(name));
    }

    /// <summary>
    ///   <para>
    ///     This method is implemented for you, but makes use of your GetDirectDependents.
    ///   </para>
    ///   <para>
    ///     Returns an enumeration of the names of all cells whose values must
    ///     be recalculated, assuming that the contents of the cell referred
    ///     to by name has changed.  The cell names are enumerated in an order
    ///     in which the calculations should be done.
    ///   </para>
    ///   <exception cref="CircularException">
    ///     If the cell referred to by name is involved in a circular dependency,
    ///     throws a CircularException.
    ///   </exception>
    ///   <para>
    ///     For example, suppose that:
    ///   </para>
    ///   <list type="number">
    ///     <item>
    ///       A1 contains 5
    ///     </item>
    ///     <item>
    ///       B1 contains the formula A1 + 2.
    ///     </item>
    ///     <item>
    ///       C1 contains the formula A1 + B1.
    ///     </item>
    ///     <item>
    ///       D1 contains the formula A1 * 7.
    ///     </item>
    ///     <item>
    ///       E1 contains 15
    ///     </item>
    ///   </list>
    ///   <para>
    ///     If A1 has changed, then A1, B1, C1, and D1 must be recalculated,
    ///     and they must be recalculated in an order which has A1 first, and B1 before C1
    ///     (there are multiple such valid orders).
    ///     The method will produce one of those enumerations.
    ///   </para>
    ///   <para>
    ///      PLEASE NOTE THAT THIS METHOD DEPENDS ON THE METHOD GetDirectDependents.
    ///      IT WON'T WORK UNTIL GetDirectDependents IS IMPLEMENTED CORRECTLY.
    ///   </para>
    /// </summary>
    /// <param name="name"> The name of the cell.  Requires that name be a valid cell name.</param>
    /// <returns>
    ///    Returns an enumeration of the names of all cells whose values must
    ///    be recalculated.
    /// </returns>
    private IEnumerable<string> GetCellsToRecalculate(string name)
    {
        LinkedList<string> changed = new();
        HashSet<string> visited = [];
        Visit(name, name, visited, changed);
        return changed;
    }

    /// <summary>
    /// Checks the changed cell's dependents using DFS. Adds the cell to the front of the recalculation list.
    /// </summary>
    /// <param name="start"> The cell to start from.</param>
    /// <param name="name">The cell to check.</param>
    /// <param name="visited">Cells that have been reached.</param>
    /// <param name="changed">Cells to recalculate.</param>
    /// <exception cref="CircularException">
    /// Throw if reach the starting cell again, indicating a circular dependency.</exception>
    private void Visit(string start, string name, ISet<string> visited, LinkedList<string> changed)
    {
        visited.Add(name);
        // Checks each of this cell's dependents.
        foreach (string n in GetDirectDependents(name))
        {
            // Returning to the starting cell indicating circular dependency.
            if (n.Equals(start))
            {
                throw new CircularException();
            }
            // If not visited, keep searching on this path.
            else if (!visited.Contains(n))
            {
                Visit(start, n, visited, changed);
            }
        }

        // Add this cell in front so it is recalculated before its dependents.
        changed.AddFirst(name);
    }

    /// <summary>
    /// Creates an empty spreadsheet.
    /// </summary>
    public Spreadsheet()
    {
    }

    /// <summary>
    ///   <para>
    ///     Return the value of the named cell, as defined by
    ///     <see cref="GetCellValue(string)"/>.
    ///   </para>
    /// </summary>
    /// <param name="name"> The cell in question. </param>
    /// <returns>
    ///   <see cref="GetCellValue(string)"/>
    /// </returns>
    /// <exception cref="InvalidNameException">
    ///   If the provided name is invalid, throws an InvalidNameException.
    /// </exception>
    public object this[string name]
    {
        get { return GetCellValue(name); }
    }


    /// <summary>
    /// True if this spreadsheet has been changed since it was
    /// created or saved (whichever happened most recently),
    /// False otherwise.
    /// </summary>
    [JsonIgnore]
    public bool Changed { get; private set; }

    /// <summary>
    /// Load the spreadsheet in JSON file in the current spreadsheet.
    /// </summary>
    /// <param name="json"> The JSON representation of the spreadsheet to load
    /// </param>
    /// <exception cref="JsonException"> 
    /// </exception>
    /// <exception cref="SpreadsheetReadWriteException"> Thrown if the JSON file cannot be deserialized.
    /// </exception>
    public void LoadJson(string json)
    {
        try
        {
            Spreadsheet? file = JsonSerializer.Deserialize<Spreadsheet>(json);

            if (file is null || file.Cells is null)
            {
                throw new JsonException("The spreadsheet must be a JSON object.");
            }

            Spreadsheet rebuilt = new();

            foreach (KeyValuePair<string, Cell> pair in file.Cells)
            {
                if (pair.Value is null || pair.Value.StringForm is null)
                {
                    throw new JsonException("Invalid cell data ");
                }

                rebuilt.SetContentsOfCell(pair.Key, pair.Value.StringForm);
            }

            Cells = rebuilt.Cells;
            _values = rebuilt._values;
            _dependencyGraph = rebuilt._dependencyGraph;

            Changed = false;
        }
        catch (Exception e)
        {
            throw new SpreadsheetReadWriteException($"Could not load spreadsheet:{e.Message}");
        }
    }

    /// <summary>
    /// Constructs a spreadsheet by reading JSON from the file and load it.
    /// <see cref="Save(string)"/>
    /// </summary>
    /// <exception cref="SpreadsheetReadWriteException">
    ///   Thrown if the file can not be loaded into a spreadsheet for any reason
    /// </exception>
    /// <param name="filename">The path to the file containing the spreadsheet to load</param>
    public Spreadsheet(string filename)
    {
        try
        {
            string json = File.ReadAllText(filename);
            LoadJson(json);
        }
        catch (Exception e)
        {
            throw new SpreadsheetReadWriteException($"Cannot load spreadsheet: {e.Message}");
        }
    }

    /// <summary>
    /// Serializes this spreadsheet to JSON.
    /// </summary>
    /// <returns> A JSON representation of this spreadsheet.
    /// </returns>
    public string GetJson()
    {
        return JsonSerializer.Serialize(this);
    }

    /// <summary>
    /// Saves the JSON representation of this spreadsheet to the file.
    /// </summary>
    /// <param name="filename"> The name (with path) of the file to save to.</param>
    /// <exception cref="SpreadsheetReadWriteException">
    ///   If there are any problems opening, writing, or closing the file,
    ///   the method should throw a SpreadsheetReadWriteException with an
    ///   explanatory message.
    /// </exception>
    public void Save(string filename)
    {
        try
        {
            string json = GetJson();
            File.WriteAllText(filename, json);
            Changed = false;
        }
        catch (Exception e)
        {
            throw new SpreadsheetReadWriteException($"Cannot save spreadsheet: {e.Message}");
        }
    }

    /// <summary>
    ///   <para>
    ///     Return the value of the named cell.
    ///   </para>
    /// </summary>
    /// <param name="name"> The cell in question. </param>
    /// <returns>
    ///   Returns the value (as opposed to the contents) of the named cell.  The return
    ///   value should be either a string, a double, or a CS3500.Formula.FormulaError.
    /// </returns>
    /// <exception cref="InvalidNameException">
    ///   If the provided name is invalid, throws an InvalidNameException.
    /// </exception>
    public object GetCellValue(string name)
    {
        string cellName = NormalizeName(name);
        if (_values.TryGetValue(cellName, out var value))
        {
            return value;
        }

        return "";
    }

    /// <summary>
    ///   <para>
    ///     Set the contents of the named cell to be the provided string
    ///     which will either represent (1) a string, (2) a number, or
    ///     (3) a formula (based on the prepended '=' character).
    ///   </para>
    ///   <para>
    ///     Rules of parsing the input string:
    ///   </para>
    ///   <list type="bullet">
    ///     <item>
    ///       <para>
    ///         If 'content' parses as a double, the contents of the named
    ///         cell becomes that double.
    ///       </para>
    ///     </item>
    ///     <item>
    ///         If the string does not begin with an '=', the contents of the
    ///         named cell becomes 'content'.
    ///     </item>
    ///     <item>
    ///       <para>
    ///         If 'content' begins with the character '=', an attempt is made
    ///         to parse the remainder of content into a Formula f using the Formula
    ///         constructor.  There are then three possibilities:
    ///       </para>
    ///       <list type="number">
    ///         <item>
    ///           If the remainder of content cannot be parsed into a Formula, a
    ///           CS3500.Formula.FormulaFormatException is thrown.
    ///         </item>
    ///         <item>
    ///           Otherwise, if changing the contents of the named cell to be f
    ///           would cause a circular dependency, a CircularException is thrown,
    ///           and no change is made to the spreadsheet.
    ///         </item>
    ///         <item>
    ///           Otherwise, the contents of the named cell becomes f.
    ///         </item>
    ///       </list>
    ///     </item>
    ///   </list>
    /// </summary>
    /// <returns>
    ///   <para>
    ///     The method returns a list consisting of the name plus the names
    ///     of all other cells whose value depends, directly or indirectly,
    ///     on the named cell. The order of the list should be any order
    ///     such that if cells are re-evaluated in that order, their dependencies
    ///     are satisfied by the time they are evaluated.
    ///   </para>
    ///   <example>
    ///     For example, if name is A1, B1 contains A1*2, and C1 contains B1+A1, the
    ///     list {A1, B1, C1} is returned.
    ///   </example>
    /// </returns>
    /// <exception cref="InvalidNameException">
    ///     If name is invalid, throws an InvalidNameException.
    /// </exception>
    /// <exception cref="CircularException">
    ///     If a formula would result in a circular dependency, throws CircularException.
    /// </exception>
    public IList<string> SetContentsOfCell(string name, string content)
    {
        string cellName = NormalizeName(name);

        IList<string> affected;

        if (double.TryParse(content, out double number))
        {
            affected = SetCellContents(cellName, number);
        }
        else if (content.StartsWith("="))
        {
            Formula formula = new(content.Substring(1));
            affected = SetCellContents(cellName, formula);
        }
        else
        {
            affected = SetCellContents(cellName, content);
        }

        // Recalculate the changed cells and its dependency order.
        foreach (string affectedName in affected)
        {
            if (!Cells.TryGetValue(affectedName, out var cell))
            {
                _values.Remove(affectedName);
            }
            else if (cell.Content is Formula storedFormula)
            {
                _values[affectedName] = storedFormula.Evaluate(variable =>
                {
                    if (_values.TryGetValue(variable, out var value) && value is double numericValue)
                    {
                        return numericValue;
                    }

                    throw new ArgumentException();
                });
            }
            else
            {
                _values[affectedName] = cell.Content;
            }
        }

        Changed = true;
        return affected;
    }
}