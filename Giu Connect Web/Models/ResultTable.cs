using System.Data;
using Microsoft.AspNetCore.Mvc.Razor;

namespace Giu_Connect_Web.Models;

// Data passed to the shared _ResultTable partial, which shows the rows returned by a Milestone 2 function.
public class ResultTable
{
    public DataTable? Table { get; set; }

    // Database error to show instead of the table.
    public string? Error { get; set; }

    // Shown when the function returned no rows.
    public string EmptyMessage { get; set; } = "Nothing to show yet.";

    // Accessible name of the table region.
    public string Label { get; set; } = "Results";

    // Columns that are returned by the function but should not be shown (for example internal IDs).
    public string[] HiddenColumns { get; set; } = Array.Empty<string>();

    // Optional buttons for each row, rendered in a last "Actions" column.
    public Func<DataRow, HelperResult>? Actions { get; set; }
}
