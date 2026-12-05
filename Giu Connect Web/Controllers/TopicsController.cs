using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Giu_Connect_Web.Models;

namespace Giu_Connect_Web.Controllers
{
    // Topic Provider - follow and update the thesis topics they submitted.
    public class TopicsController : PortalController
    {
        private const string Role = "TopicProvider";

        public TopicsController(GiuConnectContext context) : base(context)
        {
        }

        // ViewMySubmittedTopics(@provider_id), ViewTopicsWithoutCoSupervisor(), AddThesisArea and UpdateThesisTopic
        public async Task<IActionResult> Index()
        {
            if (Deny(Role) is { } denied) return denied;
            int me = CurrentPersonId!.Value;

            var (mine, mineError) = await TryQueryAsync("SELECT * FROM dbo.ViewMySubmittedTopics(@me)",
                "Could not load your topics", new SqlParameter("@me", me));
            var (noCo, noCoError) = await TryQueryAsync("SELECT * FROM dbo.ViewTopicsWithoutCoSupervisor()",
                "Could not load the topics without a co-supervisor");

            var myTopics = await _context.ThesisTopics.AsNoTracking()
                .Where(t => t.ProviderId == me)
                .OrderBy(t => t.Opp.Title)
                .Select(t => new LookupItem(t.OppId, "#" + t.OppId + " " + t.Opp.Title + " (" + t.Opp.Status + ")")).ToListAsync();
            string? none = myTopics.Count == 0 ? "You have not submitted any thesis topics yet." : null;

            return View("ActionPage", new ActionPage
            {
                Title = "My Thesis Topics",
                Intro = "Follow the thesis topics you submitted, add their research areas and update their details.",
                Forms =
                {
                    new ActionForm
                    {
                        Id = "area", Button = "Add research area", Action = "AddArea", Submit = "Add area", Unavailable = none,
                        Fields = { FormField.Select("oppId", "Thesis topic", myTopics), FormField.Select("areaId", "Research area", await Lists.ResearchAreas()) }
                    },
                    new ActionForm
                    {
                        Id = "update", Button = "Update topic", Action = "Update", Submit = "Save changes", Unavailable = none,
                        Help = "The description, capacity and closing date replace the current ones.",
                        Fields =
                        {
                            FormField.Select("oppId", "Thesis topic", myTopics),
                            new("description", "Description", "textarea") { MaxLength = 1000 },
                            new("capacity", "Capacity", "number") { Min = "1" },
                            new("appCloseDate", "Applications close", "date")
                        }
                    }
                },
                Reports =
                {
                    new ReportSection
                    {
                        Id = "mine", Title = "Topics I submitted", Table = mine, Error = mineError,
                        EmptyMessage = "You have not submitted any thesis topics yet."
                    },
                    new ReportSection
                    {
                        Id = "noco", Title = "Topics without a co-supervisor", Table = noCo, Error = noCoError,
                        EmptyMessage = "Every thesis topic has a co-supervisor."
                    }
                }
            });
        }

        // AddThesisArea(@opp_id, @area_id)
        [HttpPost]
        public async Task<IActionResult> AddArea(int oppId, int areaId)
        {
            if (Deny(Role) is { } denied) return denied;
            if (!await OwnsTopic(oppId)) Fail("Failed to add research area: Choose one of your own thesis topics.");
            else await RunAsync("AddThesisArea", "Failed to add research area", "Research area added to the topic.", ("opp_id", oppId), ("area_id", areaId));
            return RedirectToAction("Index");
        }

        // UpdateThesisTopic(@opp_id, @description, @capacity, @app_close_date)
        [HttpPost]
        public async Task<IActionResult> Update(int oppId, string description, int capacity, DateTime? appCloseDate)
        {
            if (Deny(Role) is { } denied) return denied;
            if (!await OwnsTopic(oppId)) Fail("Failed to update topic: Choose one of your own thesis topics.");
            else if (Clean(description) == null || appCloseDate == null) Fail("Failed to update topic: Description and closing date are required.");
            else if (capacity <= 0) Fail("Failed to update topic: Capacity must be greater than 0.");
            else await RunAsync("UpdateThesisTopic", "Failed to update topic", "Thesis topic updated.",
                ("opp_id", oppId), ("description", description.Trim()), ("capacity", capacity), ("app_close_date", appCloseDate.Value.Date));
            return RedirectToAction("Index");
        }

        private Task<bool> OwnsTopic(int oppId) =>
            _context.ThesisTopics.AnyAsync(t => t.OppId == oppId && t.ProviderId == CurrentPersonId);
    }
}
