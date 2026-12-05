using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Giu_Connect_Web.Models;

namespace Giu_Connect_Web.Controllers
{
    // Component 2 - Professor Visits (c) and (d), for Partner Professors.
    public class PartnerController : PortalController
    {
        private const string Role = "PartnerProfessor";

        public PartnerController(GiuConnectContext context) : base(context)
        {
        }

        // Request a visit, and view the agenda of a chosen visit with ViewVisitAgenda(@visit_id)
        public async Task<IActionResult> Visits(int? visitId)
        {
            if (Deny(Role) is { } denied) return denied;

            var visits = await _context.ProfessorVisits.AsNoTracking()
                .Where(v => v.PartnerProfId == CurrentPersonId)
                .OrderByDescending(v => v.StartDate)
                .Select(v => new { v.VisitId, v.Purpose, v.StartDate, v.EndDate, v.Status })
                .ToListAsync();
            ViewBag.MyVisits = visits
                .Select(v => new LookupItem(v.VisitId, $"{v.Purpose} ({v.StartDate:dd MMM yyyy} to {v.EndDate:dd MMM yyyy}, {v.Status})"))
                .ToList();

            // Agreements with the professor's own university, the only ones RequestVisit accepts
            int? uniId = await _context.PartnerProfessors.Where(p => p.PersonId == CurrentPersonId)
                .Select(p => (int?)p.Pdept.PartnerUniId).FirstOrDefaultAsync();
            ViewBag.Agreements = await _context.CooperationAgreements.AsNoTracking()
                .Where(a => a.PartnerUniId == uniId)
                .OrderBy(a => a.Title)
                .Select(a => new LookupItem(a.AgreementId, "#" + a.AgreementId + " " + a.Title + " (" + a.Status + ")"))
                .ToListAsync();
            ViewBag.Faculties = await _context.Faculties.AsNoTracking().OrderBy(f => f.Name)
                .Select(f => new LookupItem(f.FacultyId, f.Name)).ToListAsync();

            ViewBag.VisitId = visitId;
            if (visitId.HasValue)
            {
                bool isMine = await _context.ProfessorVisits.AnyAsync(v => v.VisitId == visitId && v.PartnerProfId == CurrentPersonId);
                if (!isMine)
                {
                    ViewBag.Error = "That visit is not one of yours. Choose a visit from the list.";
                }
                else
                {
                    var (table, error) = await TryQueryAsync("SELECT * FROM dbo.ViewVisitAgenda(@id) ORDER BY Sequence_Number",
                        "Could not load the visit agenda", new SqlParameter("@id", visitId.Value));
                    ViewBag.Agenda = table;
                    ViewBag.Error = error;
                }
            }
            return View();
        }

        // RequestVisit(@partner_prof_id, @agreement_id, @host_faculty_id, @start_date, @end_date, @purpose)
        [HttpPost]
        public async Task<IActionResult> RequestVisit(int agreementId, int hostFacultyId, DateTime? startDate, DateTime? endDate, string? purpose)
        {
            if (Deny(Role) is { } denied) return denied;

            if (startDate == null || endDate == null || string.IsNullOrWhiteSpace(purpose))
            {
                Fail("Failed to request visit: Purpose, start date and end date are required.");
                return RedirectToAction("Visits");
            }
            if (endDate < startDate)
            {
                Fail("Failed to request visit: The end date must be on or after the start date.");
                return RedirectToAction("Visits");
            }

            if (await CallProcedureAsync("RequestVisit", "Failed to request visit",
                    ("partner_prof_id", CurrentPersonId), ("agreement_id", agreementId), ("host_faculty_id", hostFacultyId),
                    ("start_date", startDate.Value.Date), ("end_date", endDate.Value.Date), ("purpose", purpose.Trim())) is (true, var message))
            {
                Succeed("Visit requested.", message);
            }
            return RedirectToAction("Visits");
        }

        // DeclarePartnerInterest(@partner_prof_id, @area_id), FindGIUCollaborators(@partner_prof_id)
        // and ViewMyUniversityPrograms(@partner_prof_id)
        public async Task<IActionResult> Research()
        {
            if (Deny(Role) is { } denied) return denied;
            int me = CurrentPersonId!.Value;

            var myAreas = await _context.PartnerProfessors.AsNoTracking()
                .Where(p => p.PersonId == me)
                .SelectMany(p => p.Areas)
                .OrderBy(a => a.Name)
                .Select(a => new LookupItem(a.AreaId, a.Name)).ToListAsync();
            var newAreas = (await Lists.ResearchAreas()).Where(a => myAreas.All(m => m.Id != a.Id)).ToList();

            var (collaborators, collaboratorsError) = await TryQueryAsync(
                "SELECT * FROM dbo.FindGIUCollaborators(@me) ORDER BY Shared_Research_Areas DESC",
                "Could not find collaborators", new SqlParameter("@me", me));
            var (programs, programsError) = await TryQueryAsync("SELECT * FROM dbo.ViewMyUniversityPrograms(@me)",
                "Could not load your university's programs", new SqlParameter("@me", me));

            return View("ActionPage", new ActionPage
            {
                Title = "Research Interests & Collaborators",
                Intro = "Declare your research areas to find GIU academics who work in the same areas.",
                Forms =
                {
                    new ActionForm
                    {
                        Id = "declare", Button = "Declare interest", Action = "DeclareInterest", Submit = "Declare interest",
                        Unavailable = newAreas.Count == 0 ? "You have already declared every research area." : null,
                        Fields = { FormField.Select("areaId", "Research area", newAreas) }
                    }
                },
                Reports =
                {
                    new ReportSection
                    {
                        Id = "areas", Title = "My research interests",
                        Facts = { ("Declared areas", myAreas.Count == 0 ? "None yet" : string.Join(", ", myAreas.Select(a => a.Name))) }
                    },
                    new ReportSection
                    {
                        Id = "collaborators", Title = "Possible GIU collaborators", Table = collaborators, Error = collaboratorsError,
                        EmptyMessage = "No GIU academic shares your research interests yet."
                    },
                    new ReportSection
                    {
                        Id = "programs", Title = "My university's programs", Table = programs, Error = programsError,
                        EmptyMessage = "No programs have been added for your university yet."
                    }
                }
            });
        }

        [HttpPost]
        public async Task<IActionResult> DeclareInterest(int areaId)
        {
            if (Deny(Role) is { } denied) return denied;
            await RunAsync("DeclarePartnerInterest", "Failed to declare interest", "Research interest declared.",
                ("partner_prof_id", CurrentPersonId), ("area_id", areaId));
            return RedirectToAction("Research");
        }

        // AcceptCoSupervision(@opp_id, @co_supervisor_id), ViewCoSupervisedTopics(@co_supervisor_id)
        // and ViewTopicsWithoutCoSupervisor()
        public async Task<IActionResult> CoSupervision()
        {
            if (Deny(Role) is { } denied) return denied;
            int me = CurrentPersonId!.Value;

            var available = await _context.ThesisTopics.AsNoTracking()
                .Where(t => t.CoSupervisorId == null && t.Opp.Status == "Open")
                .OrderBy(t => t.Opp.Title)
                .Select(t => new LookupItem(t.OppId, "#" + t.OppId + " " + t.Opp.Title)).ToListAsync();
            var (mine, mineError) = await TryQueryAsync("SELECT * FROM dbo.ViewCoSupervisedTopics(@me)",
                "Could not load your co-supervised topics", new SqlParameter("@me", me));
            var (open, openError) = await TryQueryAsync("SELECT * FROM dbo.ViewTopicsWithoutCoSupervisor()",
                "Could not load the topics without a co-supervisor");

            return View("ActionPage", new ActionPage
            {
                Title = "Thesis Co-Supervision",
                Intro = "Co-supervise GIU thesis topics that do not have a co-supervisor yet.",
                Forms =
                {
                    new ActionForm
                    {
                        Id = "accept", Button = "Accept co-supervision", Action = "AcceptCoSupervision", Submit = "Accept co-supervision",
                        Unavailable = available.Count == 0 ? "Every open thesis topic already has a co-supervisor." : null,
                        Fields = { FormField.Select("oppId", "Thesis topic", available) }
                    }
                },
                Reports =
                {
                    new ReportSection
                    {
                        Id = "mine", Title = "Topics I co-supervise", Table = mine, Error = mineError,
                        EmptyMessage = "You do not co-supervise any thesis topics yet."
                    },
                    new ReportSection
                    {
                        Id = "open", Title = "Topics without a co-supervisor", Table = open, Error = openError,
                        EmptyMessage = "Every thesis topic has a co-supervisor."
                    }
                }
            });
        }

        [HttpPost]
        public async Task<IActionResult> AcceptCoSupervision(int oppId)
        {
            if (Deny(Role) is { } denied) return denied;
            await RunAsync("AcceptCoSupervision", "Failed to accept co-supervision", "You are now the co-supervisor of this topic.",
                ("opp_id", oppId), ("co_supervisor_id", CurrentPersonId));
            return RedirectToAction("CoSupervision");
        }
    }
}
