using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Giu_Connect_Web.Models;

namespace Giu_Connect_Web.Controllers
{
    // Company Representative - Industry Placements: company profile, offering and closing placements,
    // and reviewing applicants with their skill match.
    public class CompanyController : PortalController
    {
        private const string Role = "CompanyRep";

        public CompanyController(GiuConnectContext context) : base(context)
        {
        }

        // UpdateCompanyProfile(@person_id, @company_name, @sector, @position, @location).
        // The form is on the dashboard, next to the rest of the profile.
        [HttpPost]
        public async Task<IActionResult> UpdateProfile(string companyName, string sector, string position, string location)
        {
            if (Deny(Role) is { } denied) return denied;
            if (Clean(companyName) == null || Clean(sector) == null || Clean(position) == null || Clean(location) == null)
                Fail("Failed to update company profile: Company name, sector, position and location are all required.");
            else
                await RunAsync("UpdateCompanyProfile", "Failed to update company profile", "Company profile updated.",
                    ("person_id", CurrentPersonId), ("company_name", companyName.Trim()), ("sector", sector.Trim()),
                    ("position", position.Trim()), ("location", location.Trim()));
            return RedirectToAction("Index", "Home");
        }

        // ViewMyPlacements(@rep_id), OfferPlacement, ClosePlacement, and for a chosen placement
        // ViewPlacementApplicants(@opp_id, @rep_id) with GetSkillMatch(@student_id, @opp_id) for each applicant.
        public async Task<IActionResult> Placements(int? oppId)
        {
            if (Deny(Role) is { } denied) return denied;
            int me = CurrentPersonId!.Value;

            var (placements, placementsError) = await TryQueryAsync("SELECT * FROM dbo.ViewMyPlacements(@rep)",
                "Could not load your placements", new SqlParameter("@rep", me));

            // Open opportunities no other company has offered yet
            var offerable = await _context.Opportunities.AsNoTracking()
                .Where(o => o.Status == "Open" && o.OfferedByRepId == null)
                .OrderBy(o => o.Title)
                .Select(o => new LookupItem(o.OppId, "#" + o.OppId + " " + o.Title + " (" + o.Type + ")")).ToListAsync();
            var mine = await _context.Opportunities.AsNoTracking()
                .Where(o => o.OfferedByRepId == me)
                .OrderBy(o => o.Title)
                .Select(o => new { o.OppId, o.Title, o.Status }).ToListAsync();
            var mineOpen = mine.Where(o => o.Status == "Open").Select(o => new LookupItem(o.OppId, "#" + o.OppId + " " + o.Title)).ToList();
            var mineAll = mine.Select(o => new LookupItem(o.OppId, "#" + o.OppId + " " + o.Title + " (" + o.Status + ")")).ToList();

            DataTable? applicants = null;
            string? applicantsError = null;
            if (oppId.HasValue)
            {
                if (mine.All(o => o.OppId != oppId))
                    applicantsError = "That placement is not one of yours. Choose one from the list.";
                else
                    (applicants, applicantsError) = await TryQueryAsync(
                        "SELECT a.*, dbo.GetSkillMatch(a.student_id, @opp) AS [Skill match %] FROM dbo.ViewPlacementApplicants(@opp, @rep) a",
                        "Could not load the applicants", new SqlParameter("@opp", oppId.Value), new SqlParameter("@rep", me));
            }

            return View("ActionPage", new ActionPage
            {
                Title = "Industry Placements",
                Intro = "Offer open opportunities as industry placements from your company, follow their applications and close them when they are filled.",
                Forms =
                {
                    new ActionForm
                    {
                        Id = "offer", Button = "Offer a placement", Action = "Offer", Submit = "Offer placement",
                        Unavailable = offerable.Count == 0 ? "There are no open opportunities that can be offered right now." : null,
                        Fields = { FormField.Select("oppId", "Opportunity", offerable) }
                    },
                    new ActionForm
                    {
                        Id = "close", Button = "Close a placement", Action = "Close", Submit = "Close placement", Danger = true,
                        Confirm = "Close this placement? Students will no longer be able to apply.",
                        Unavailable = mineOpen.Count == 0 ? "You have no open placements." : null,
                        Fields = { FormField.Select("oppId", "Placement", mineOpen) }
                    }
                },
                Reports =
                {
                    new ReportSection
                    {
                        Id = "mine", Title = "My placements", Table = placements, Error = placementsError,
                        EmptyMessage = "You have not offered any placements yet."
                    },
                    new ReportSection
                    {
                        Id = "applicants", Title = "Applicants",
                        Description = "Skill match is the share of the placement's required skills the student has.",
                        Unavailable = mineAll.Count == 0 ? "Applicants appear here once you offer a placement." : null,
                        Fields = { FormField.Select("oppId", "Placement", mineAll, oppId) },
                        Shown = oppId.HasValue, Table = applicants, Error = applicantsError,
                        HiddenColumns = new[] { "student_id" },
                        EmptyMessage = "No students have applied to this placement yet."
                    }
                }
            });
        }

        // OfferPlacement(@opp_id, @offered_by_rep_id)
        [HttpPost]
        public async Task<IActionResult> Offer(int oppId)
        {
            if (Deny(Role) is { } denied) return denied;
            await RunAsync("OfferPlacement", "Failed to offer placement", "Placement offered.", ("opp_id", oppId), ("offered_by_rep_id", CurrentPersonId));
            return RedirectToAction("Placements");
        }

        // ClosePlacement(@opp_id, @offered_by_rep_id)
        [HttpPost]
        public async Task<IActionResult> Close(int oppId)
        {
            if (Deny(Role) is { } denied) return denied;
            await RunAsync("ClosePlacement", "Failed to close placement", "Placement closed.", ("opp_id", oppId), ("offered_by_rep_id", CurrentPersonId));
            return RedirectToAction("Placements");
        }
    }
}
