// <copyright file="SpreadsheetPage.razor.cs" company="UofU-CS3500">
// Copyright (c) 2024 UofU-CS3500. All rights reserved.
// </copyright>

using System.Diagnostics;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;

using SpreadsheetModel = Spreadsheets.Spreadsheet;
using Formula;
using Microsoft.AspNetCore.Components.Web;
using Spreadsheets;
using Microsoft.VisualBasic.CompilerServices;

namespace GUI.Components.Pages;

/// <summary>
/// TODO: Fill in
/// </summary>
public partial class SpreadsheetPage
{
    /// <summary>
    /// Based on your computer, you could shrink/grow this value based on performance.
    /// </summary>
    private const int Rows = 50;

    /// <summary>
    /// Number of columns, which will be labeled A-Z.
    /// </summary>
    private const int Cols = 26;

    /// <summary>
    /// Provides an easy way to convert from an index to a letter (0 -> A)
    /// </summary>
    private char[] Alphabet { get; } = "ABCDEFGHIJKLMNOPQRSTUVWXYZ".ToCharArray();


    /// <summary>
    ///   Gets or sets the name of the file to be saved
    /// </summary>
    private string FileSaveName { get; set; } = "Spreadsheet.sprd";


    /// <summary>
    ///   <para> Gets or sets the data for all the cells in the spreadsheet GUI. </para>
    ///   <remarks>Backing Store for HTML</remarks>
    /// </summary>
    private string[,] CellsBackingStore { get; set; } = new string[Rows, Cols];
    
    /// <summary>
    /// Creates an empty spreadsheet when the application starts.
    /// </summary>
    private SpreadsheetModel Sheet { get; set; } = new();
    
    /// <summary>
    /// Row index of the selected cell. Starting at 0.
    /// </summary>
    private int SelectedRow { get; set; } = 0;

    /// <summary>
    /// Column index of the selected cell. Starting at 0.
    /// </summary>
    private int SelectedCol { get; set; } = 0;
    
    /// <summary>
    /// Cell name of the selected cell.
    /// </summary>
    private string SelectedCell
    {
        get
        {
            return $"{Alphabet[SelectedCol]}{SelectedRow + 1}";
        }
    }

    /// <summary>
    /// Value of the selected cell.
    /// </summary>
    private string SelectedCellValue
    {
        get
        {
            object val = Sheet.GetCellValue(SelectedCell);

            if (val is FormulaError error) return error.Reason;

            return val.ToString() ?? "";
        }
    }

    /// <summary>
    /// The user input of the cell.
    /// </summary>
    private string CellInput { get; set; } = "";
    
    /// <summary>
    /// The error message displayed if any error occurs.
    /// </summary>
    private string ErrorMessage { get; set; } = "";

    /// <summary>
    /// Determines whether the dashboard is visible.
    /// </summary>
    private bool ShowDashboard { get; set; } = false;

    /// <summary>
    /// The column selected for the dashboard.
    /// </summary>
    private string DashboardColumn { get; set; } = "A";
    
    /// <summary>
    /// Whether the dashboard uses selected cells.
    /// </summary>
    private bool DashboardUseSelection { get; set; } = false;

    /// <summary>
    /// Stores cells selected for data analysis.
    /// </summary>
    private HashSet<string> SelectedAnalyticsCells { get; } = new();


    /// <summary>
    /// Handler for when a cell is clicked
    /// </summary>
    /// <param name="row">The row component of the cell's coordinates</param>
    /// <param name="col">The column component of the cell's coordinates</param>
    private void CellClicked( int row, int col )
    {
        ErrorMessage = "";
        if (ShowDashboard && DashboardUseSelection)
        {
            string name = $"{Alphabet[col]}{row + 1}";

            if (!SelectedAnalyticsCells.Add(name))
            {
                SelectedAnalyticsCells.Remove(name);
            }
            return;
        }
        SelectedRow = row;
        SelectedCol = col;
        
        CellInput = GetSelectedCellContents();
    }
    
    /// <summary>
    /// Determines if the cell is the selected one.
    /// </summary>
    /// <param name="row"> The row index of the cell.</param>
    /// <param name="col"> The column index of the cell. </param>
    /// <returns> The CSS class used to highlight the selected cell if the coordinates are correct,
    /// otherwise an empty string.
    /// </returns>
    private string GetCellClass(int row, int col)
    {
        if (ShowDashboard && DashboardUseSelection)
        {
            string name = $"{Alphabet[col]}{row + 1}";

            if (SelectedAnalyticsCells.Contains(name))
            {
                return "analytics-selected-cell";
            }
            return "";
        }
        if (row == SelectedRow && col == SelectedCol)
        {
            return "selected-cell";
        }
        return "";
    }

    /// <summary>
    /// Gets the selected cell's contents.
    /// </summary>
    /// <returns> The selected cell contents.
    /// </returns>
    private string GetSelectedCellContents()
    {
        object content = Sheet.GetCellContents(SelectedCell);
        
        if(content is Formula.Formula formula) return "=" + formula.ToString();
        return content.ToString() ?? "";
    }

    
    /// <summary>
    /// Gets numeric values from the selected column or selected cells.
    /// Text, empty cells, and formula errors are ignored.
    /// </summary>
    /// <returns>A list of cell names and their numeric values.</returns>
    private List<(string Cell, double Value)> GetDashboardData()
    {
        List<(string Cell, double Value)> data = new();
        
        if (DashboardUseSelection)
        {
            foreach (string name in SelectedAnalyticsCells.OrderBy(name => name))
            {
                object value = Sheet.GetCellValue(name);

                if (value is double number && double.IsFinite(number))
                {
                    data.Add((name, number));
                }
            }
            return data;
        }
        for (int row = 1; row <= Rows; row++)
        {
            string name = DashboardColumn + row;
            object value = Sheet.GetCellValue(name);

            if (value is double number && double.IsFinite(number))
            {
                data.Add((name, number));
            }
        }

        return data;
    }
    
    
    /// <summary>
    /// Shows or hides the dashboard and resets selection mode when closed.
    /// </summary>
    private void ToggleDashboard()
    {
        ShowDashboard = !ShowDashboard;
        if (!ShowDashboard)
        {
            DashboardUseSelection = false;
        }
    }

    /// <summary>
    /// Checks whether a cell name is within the valid spreadsheet range (A1-Z50)
    /// Cell names are case-insensitive
    /// </summary>
    /// <returns>True if the cell is within the grid; otherwise, false.</returns>
    private static bool IsCellInGrid(string name)
    {
        name = name.ToUpperInvariant();
        if (name.Length < 2 || name[0] < 'A' || name[0] > 'Z')
        {
            return false;
        }
        string rowText = name.Substring(1);

        if (!int.TryParse(rowText, out int row))
        {
            return false;
        }
        return row >= 1 && row <= 50 && rowText == row.ToString();
    }

    /// <summary>
    /// Updates the display of the spreadsheet when the selected cell is edited.
    /// Restore any changes if any error occurs.
    /// </summary>
    private void UpdateCell()
    {
        try
        {
            if (CellInput.StartsWith("="))
            {
                Formula.Formula formula = new(CellInput.Substring(1));
                foreach (string variable in formula.GetVariables())
                {
                    if (!IsCellInGrid(variable))
                    {
                        throw new FormulaFormatException(
                            $"Cell {variable} is outside the A1-Z50 grid.");
                    }
                }
            }
            IList<string> affectedCells = Sheet.SetContentsOfCell(SelectedCell, CellInput);

            foreach (string cell in affectedCells)
            {
                int column = Array.IndexOf(Alphabet, cell[0]);
                int row = int.Parse(cell.Substring(1)) - 1;

                object val = Sheet.GetCellValue(cell);

                if (val is FormulaError error) CellsBackingStore[row, column] = error.Reason;
                else CellsBackingStore[row, column] = val.ToString() ?? "";
            }
            
            ErrorMessage = "";
        }
        catch (FormulaFormatException e)
        {
            ErrorMessage = e.Message;
            CellInput = GetSelectedCellContents();
        }
        catch (CircularException e)
        {
            ErrorMessage = "Circular reference detected in " + SelectedCell + ". The cell was not changed.";
            CellInput = GetSelectedCellContents();
        }
    }

    /// <summary>
    /// Saves the current cell contents when Enter is pressed.
    /// </summary>
    /// <param name="eventArgs"> The pressed key.
    /// </param>
    private void HandleCellInputKeyDown(KeyboardEventArgs eventArgs)
    {
        if(eventArgs.Key == "Enter") UpdateCell();
    }

    /// <summary>
    /// Clears the current cell contents when Delete is pressed.
    /// </summary>
    /// <param name="eventArgs"> The pressed key.
    /// </param>
    private void HandleGridKeyDown(KeyboardEventArgs eventArgs)
    {
        if (ShowDashboard && DashboardUseSelection)
        {
            return;
        }
        if (eventArgs.Key == "Delete")
        {
            CellInput = "";
            UpdateCell();
        }
    }

    /// <summary>
    /// Replace the current spreadsheet with a new empty one.
    /// </summary>
    private void NewSpreadSheet()
    {
        Sheet = new SpreadsheetModel();
        CellsBackingStore = new string[Rows, Cols];

        SelectedRow = 0;
        SelectedCol = 0;

        CellInput = "";
        ErrorMessage = "";
        SelectedAnalyticsCells.Clear();
        DashboardUseSelection = false;
    }

    /// <summary>
    /// Saves the current spreadsheet, by providing a download of a file
    /// containing the json representation of the spreadsheet.
    /// </summary>
    private async void SaveFile()
    {
        string json = Sheet.GetJson();
        await JsRuntime.InvokeVoidAsync( "downloadFile", FileSaveName, 
            json );
    }

    /// <summary>
    /// This method will run when the file chooser is used, for loading a file.
    /// Uploads a file containing a json representation of a spreadsheet, and 
    /// replaces the current sheet with the loaded one.
    /// </summary>
    /// <param name="args">The event arguments, which contains the selected file name</param>
    private async void HandleFileChooser( EventArgs args )
    {
        try
        {
            string fileContent = string.Empty;

            InputFileChangeEventArgs eventArgs = args as InputFileChangeEventArgs ?? throw new Exception("unable to get file name");
            if ( eventArgs.FileCount == 1 )
            {
                var file = eventArgs.File;
                if ( file is null )
                {
                    return;
                }

                using var stream = file.OpenReadStream();
                using var reader = new StreamReader(stream);

                // fileContent will contain the contents of the loaded file
                fileContent = await reader.ReadToEndAsync();
                
                SpreadsheetModel newSheet = new();
                newSheet.LoadJson(fileContent);
                string[,] newCells = new string[Rows, Cols];
                foreach (string name in newSheet.GetNamesOfAllNonemptyCells())
                {
                    if (!IsCellInGrid(name))
                    {
                        throw new Exception("Cell outside the grid: " + name);
                    }
                    if (newSheet.GetCellContents(name) is Formula.Formula formula)
                    {
                        foreach (string variable in formula.GetVariables())
                        {
                            if (!IsCellInGrid(variable))
                            {
                                throw new Exception("Cell outside the grid: " + variable);
                            }
                        }
                    }
                    int col = name[0] - 'A';
                    int row = int.Parse(name.Substring(1)) - 1;

                    object value = newSheet.GetCellValue(name);
                    string displayValue;

                    if (value is FormulaError error)
                    {
                        displayValue = error.Reason;
                    }
                    else
                    {
                        displayValue = value.ToString() ?? "";
                    }

                    newCells[row, col] = displayValue;
                }
                
                Sheet = newSheet;
                CellsBackingStore = newCells;
                CellInput = GetSelectedCellContents();
                ErrorMessage = "";
                SelectedAnalyticsCells.Clear();
                DashboardUseSelection = false;
                StateHasChanged();

            }
        }
        catch ( Exception e )
        {
            ErrorMessage = "Failed to load spreadsheet: " + e.Message;
            Debug.WriteLine("an error occurred while loading the file..." + e);
            StateHasChanged();
        }
    }

}
