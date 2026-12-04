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

            if (await CallProcedureAsync("RequestVisit", "Failed to request visit",
                    ("partner_prof_id", CurrentPersonId), ("agreement_id", agreementId), ("host_faculty_id", hostFacultyId),
                    ("start_date", startDate.Value.Date), ("end_date", endDate.Value.Date), ("purpose", purpose.Trim())) is (true, var message))
            {
                Succeed("Visit requested.", message);
            }
            return RedirectToAction("Visits");
        }
    }
}
