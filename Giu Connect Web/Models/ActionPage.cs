using System.Data;
using Microsoft.AspNetCore.Mvc.Razor;

namespace Giu_Connect_Web.Models;

// Describes a page made of action buttons (each opens a form that calls a Milestone 2 procedure)
// and report sections (each shows the rows a Milestone 2 function returned). It is rendered by
// Views/Shared/ActionPage.cshtml, so every page built this way looks and behaves the same.
public class ActionPage
{
    public string Title { get; init; } = "";
    public string? Intro { get; init; }
    public List<ActionForm> Forms { get; init; } = new();
    public List<ReportSection> Reports { get; init; } = new();
}

// One button that opens a form posting to a controller action.
public class ActionForm
{
    public string Id { get; init; } = "";
    public string Button { get; init; } = "";
    public string Action { get; init; } = "";
    public string Submit { get; init; } = "Save";
    public string? Confirm { get; init; }
    public bool Danger { get; init; }
    public List<FormField> Fields { get; init; } = new();
    // Shown instead of the form when there is nothing the form could act on (for example an empty list).
    public string? Unavailable { get; init; }
    public string? Help { get; init; }
}

// One section that shows the result of a Milestone 2 function, optionally after choosing values.
public class ReportSection
{
    public string Id { get; init; } = "";
    public string Title { get; init; } = "";
    public string? Description { get; init; }
    public string? Action { get; init; }
    public List<FormField> Fields { get; init; } = new();
    public string Submit { get; init; } = "Show";
    // Hidden values kept when this section's form is sent (so other choices on the page stay selected).
    public Dictionary<string, string?> Keep { get; init; } = new();
    public bool Shown { get; init; } = true;
    public DataTable? Table { get; init; }
    public string? Error { get; init; }
    public string EmptyMessage { get; init; } = "Nothing to show yet.";
    public List<(string Label, string Value)> Facts { get; init; } = new();
    public Func<DataRow, HelperResult>? Actions { get; init; }
    public string[] HiddenColumns { get; init; } = Array.Empty<string>();
    public string? Unavailable { get; init; }
}

// One input in a form. Kind is text, textarea, number, decimal, date, select or choice.
public class FormField
{
    public FormField(string name, string label, string kind = "text", bool required = true)
    {
        Name = name;
        Label = label;
        Kind = kind;
        Required = required;
    }

    public string Name { get; }
    public string Label { get; }
    public string Kind { get; }
    public bool Required { get; }
    public IReadOnlyList<LookupItem>? Options { get; init; }
    public IReadOnlyList<string>? Choices { get; init; }
    public string? Value { get; init; }
    public string? Placeholder { get; init; }
    public string? Help { get; init; }
    public int? MaxLength { get; init; }
    public string? Min { get; init; }

    public static FormField Select(string name, string label, IReadOnlyList<LookupItem> options, int? selected = null, bool required = true) =>
        new(name, label, "select", required) { Options = options, Value = selected?.ToString() };

    public static FormField Choice(string name, string label, IReadOnlyList<string> choices, string? selected = null, bool required = true) =>
        new(name, label, "choice", required) { Choices = choices, Value = selected };
}
