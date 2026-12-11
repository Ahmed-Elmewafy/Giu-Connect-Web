namespace Giu_Connect_Web.Models;

// A section heading and its group of function tiles on the dashboard.
public record DashboardGroup(string Id, string Title, string Summary, params DashboardLink[] Items);

// One function tile on the dashboard.
public record DashboardLink(string Controller, string Action, string Title, string Description);
