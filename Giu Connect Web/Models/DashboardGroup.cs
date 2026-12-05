namespace Giu_Connect_Web.Models;

// One button on the dashboard that opens a group of related functions.
public record DashboardGroup(string Id, string Title, string Summary, params DashboardLink[] Items);

// One function inside a dashboard group.
public record DashboardLink(string Controller, string Action, string Title, string Description);
