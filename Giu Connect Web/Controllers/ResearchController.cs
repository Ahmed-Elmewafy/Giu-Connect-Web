using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Giu_Connect_Web.Models;

namespace Giu_Connect_Web.Controllers
{
    // Component 5 - Research Collaboration.
    public class ResearchController : PortalController
    {
        public ResearchController(GiuConnectContext context) : base(context)
        {
        }

        // (a) GIU Academics create a research project and become its principal investigator
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            if (Deny("GIUAcademic") is { } denied) return denied;

            ViewBag.ResearchAgreements = await _context.ResearchAgreements.AsNoTracking()
                .Where(r => r.Agreement.Status == "Active")
                .OrderBy(r => r.Agreement.Title)
                .Select(r => new LookupItem(r.AgreementId, "#" + r.AgreementId + " " + r.Agreement.Title + " - " + r.Agreement.PartnerUni.Uni.Name))
                .ToListAsync();
            return View();
        }

        // CreateResearchProject(@title, @description, @start_date, @end_date, @res_agreement_id, @academic_id)
        [HttpPost]
        public async Task<IActionResult> Create(string title, string? description, DateTime? startDate, DateTime? endDate, int? resAgreementId)
        {
            if (Deny("GIUAcademic") is { } denied) return denied;

            if (string.IsNullOrWhiteSpace(title) || startDate == null || endDate == null)
            {
                Fail("Failed to create research project: Title, start date and end date are required.");
                return RedirectToAction("Create");
            }

            if (await CallProcedureAsync("CreateResearchProject", "Failed to create research project",
                    ("title", title.Trim()), ("description", description?.Trim() ?? ""), ("start_date", startDate.Value.Date),
                    ("end_date", endDate.Value.Date), ("res_agreement_id", resAgreementId), ("academic_id", CurrentPersonId)) is (true, var message))
            {
                Succeed($"Research project '{title}' created. You are its principal investigator.", message);
            }
            return RedirectToAction("Create");
        }

        // (b) and (c) Partner Professors join projects and view the projects they take part in
        public async Task<IActionResult> MyProjects()
        {
            if (Deny("PartnerProfessor") is { } denied) return denied;

            // ViewMyResearchProjects(@partner_prof_id)
            var (table, error) = await TryQueryAsync("SELECT * FROM dbo.ViewMyResearchProjects(@id)",
                "Could not load your research projects", new SqlParameter("@id", CurrentPersonId!.Value));
            ViewBag.Projects = table;
            ViewBag.Error = error;

            ViewBag.ProjectChoices = await _context.ResearchProjects.AsNoTracking()
                .Where(p => !p.PpParticipates.Any(pp => pp.PartnerProfId == CurrentPersonId))
                .OrderBy(p => p.Title)
                .Select(p => new LookupItem(p.ProjectId, "#" + p.ProjectId + " " + p.Title + " (" + p.Status + ")"))
                .ToListAsync();
            return View();
        }

        // JoinResearchProject(@partner_prof_id, @project_id, @role)
        [HttpPost]
        public async Task<IActionResult> Join(int projectId, string role)
        {
            if (Deny("PartnerProfessor") is { } denied) return denied;

            if (string.IsNullOrWhiteSpace(role))
            {
                Fail("Failed to join project: Please enter your role in the project.");
                return RedirectToAction("MyProjects");
            }

            if (await CallProcedureAsync("JoinResearchProject", "Failed to join project",
                    ("partner_prof_id", CurrentPersonId), ("project_id", projectId), ("role", role.Trim())) is (true, var message))
            {
                Succeed("You joined the research project.", message);
            }
            return RedirectToAction("MyProjects");
        }
    }
}
