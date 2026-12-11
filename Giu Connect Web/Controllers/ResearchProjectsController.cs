using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Giu_Connect_Web.Models;

namespace Giu_Connect_Web.Controllers
{
    // Component 5 - Research Collaboration.
    public class ResearchProjectsController : PortalController
    {
        public ResearchProjectsController(GiuConnectContext context) : base(context)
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
                .Select(r => new LookupItem(r.AgreementId, r.Agreement.Title + " - " + r.Agreement.PartnerUni.Uni.Name))
                .ToListAsync();
            return View();
        }

        // CreateResearchProject(@title, @description, @start_date, @end_date, @res_agreement_id, @academic_id)
        [HttpPost]
        public async Task<IActionResult> Create(string title, string? description, DateTime? startDate, DateTime? endDate, int? resAgreementId)
        {
            if (Deny("GIUAcademic") is { } denied) return denied;

            if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(description) || startDate == null || endDate == null)
            {
                Fail("Failed to create research project: Title, description, start date and end date are required.");
                return RedirectToAction("Create");
            }
            if (endDate < startDate)
            {
                Fail("Failed to create research project: The end date must be on or after the start date.");
                return RedirectToAction("Create");
            }

            if (await CallProcedureAsync("CreateResearchProject", "Failed to create research project",
                    ("title", title.Trim()), ("description", description.Trim()), ("start_date", startDate.Value.Date),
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
                .Select(p => new LookupItem(p.ProjectId, p.Title + " (" + p.Status + ")"))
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
            if (role.Trim().Length > 50)
            {
                Fail("Failed to join project: Role must be 50 characters or fewer.");
                return RedirectToAction("MyProjects");
            }

            if (await CallProcedureAsync("JoinResearchProject", "Failed to join project",
                    ("partner_prof_id", CurrentPersonId), ("project_id", projectId), ("role", role.Trim())) is (true, var message))
            {
                Succeed("You joined the research project.", message);
            }
            return RedirectToAction("MyProjects");
        }

        public static readonly string[] OutputTypes = { "Publication", "Deliverable", "Dataset", "Report" };
        public static readonly string[] OutputStatuses = { "Pending", "Published" };

        // GIU Academics manage the projects they take part in: AddProjectArea, AddGIUParticipant,
        // AddProjectDeadline, RecordResearchOutput, LinkProjectToFunding, ViewProjectOutputs(@project_id)
        // and GetMyProjectDeadlines(@academic_id, @days_ahead).
        public async Task<IActionResult> Manage(int? projectId, int? days)
        {
            if (Deny("GIUAcademic") is { } denied) return denied;
            int me = CurrentPersonId!.Value;
            days = days is >= 0 ? days : 30;

            var projects = await _context.GiuParticipates.AsNoTracking()
                .Where(g => g.AcademicId == me)
                .OrderBy(g => g.Project.Title)
                .Select(g => new LookupItem(g.ProjectId, g.Project.Title + " (" + g.Project.Status + ")"))
                .ToListAsync();
            if (projectId.HasValue && projects.All(p => p.Id != projectId)) projectId = null;

            DataTable? outputs = null;
            string? outputsError = null;
            if (projectId.HasValue)
            {
                (outputs, outputsError) = await TryQueryAsync("SELECT * FROM dbo.ViewProjectOutputs(@id)",
                    "Could not load the project's outputs", new SqlParameter("@id", projectId.Value));
            }
            var (deadlines, deadlinesError) = await TryQueryAsync(
                "SELECT * FROM dbo.GetMyProjectDeadlines(@me, @days) ORDER BY Deadline",
                "Could not load your deadlines", new SqlParameter("@me", me), new SqlParameter("@days", days.Value));

            var hidden = new FormField("projectId", "Project", "select") { Options = projects, Value = projectId?.ToString() };
            string? noProject = projects.Count == 0 ? "You do not take part in any research project yet. Create one first." : null;
            var areas = await Lists.ResearchAreas();
            var academics = await Lists.GiuAcademics();
            var funds = await Lists.FundingOpportunities();

            return View("ActionPage", new ActionPage
            {
                Title = "Manage Research Projects",
                Intro = "Add research areas, GIU participants, deadlines, outputs and funding to the projects you take part in.",
                Forms =
                {
                    new ActionForm
                    {
                        Id = "area", Button = "Add research area", Action = "AddArea", Submit = "Add area", Unavailable = noProject,
                        Fields = { hidden, FormField.Select("areaId", "Research area", areas) }
                    },
                    new ActionForm
                    {
                        Id = "participant", Button = "Add GIU participant", Action = "AddParticipant", Submit = "Add participant", Unavailable = noProject,
                        Fields = { hidden, FormField.Select("academicId", "GIU academic", academics), new("role", "Role in the project") { MaxLength = 50, Placeholder = "Example: Co-Investigator" } }
                    },
                    new ActionForm
                    {
                        Id = "deadline", Button = "Add deadline", Action = "AddDeadline", Submit = "Add deadline", Unavailable = noProject,
                        Fields = { hidden, new("deadline", "Deadline", "date") }
                    },
                    new ActionForm
                    {
                        Id = "output", Button = "Record output", Action = "RecordOutput", Submit = "Record output", Unavailable = noProject,
                        Fields =
                        {
                            hidden,
                            FormField.Choice("type", "Type", OutputTypes),
                            new("title", "Title") { MaxLength = 200 },
                            new("date", "Date", "date"),
                            new("reference", "Reference", "text", false) { MaxLength = 200, Placeholder = "Example: DOI or link" },
                            FormField.Choice("status", "Status", OutputStatuses)
                        }
                    },
                    new ActionForm
                    {
                        Id = "fund", Button = "Link funding", Action = "LinkFunding", Submit = "Link funding",
                        Unavailable = noProject ?? (funds.Count == 0 ? "There are no funding opportunities yet." : null),
                        Fields = { hidden, FormField.Select("fundId", "Funding opportunity", funds) }
                    }
                },
                Reports =
                {
                    new ReportSection
                    {
                        Id = "outputs", Title = "Project outputs", Unavailable = noProject,
                        Fields = { FormField.Select("projectId", "Project", projects, projectId) },
                        Keep = { ["days"] = days.ToString() },
                        Shown = projectId.HasValue,
                        Table = outputs, Error = outputsError, EmptyMessage = "No outputs have been recorded for this project yet."
                    },
                    new ReportSection
                    {
                        Id = "deadlines", Title = "My upcoming deadlines",
                        Description = "Deadlines of every project you take part in.",
                        Fields = { new("days", "Within the next (days)", "number") { Value = days.ToString() } },
                        Keep = { ["projectId"] = projectId?.ToString() },
                        Table = deadlines, Error = deadlinesError, EmptyMessage = $"No deadlines in the next {days} days."
                    }
                }
            });
        }

        // AddProjectArea(@project_id, @area_id)
        [HttpPost]
        public async Task<IActionResult> AddArea(int projectId, int areaId)
        {
            if (Deny("GIUAcademic") is { } denied) return denied;
            await RunAsync("AddProjectArea", "Failed to add research area", "Research area added to the project.", ("project_id", projectId), ("area_id", areaId));
            return RedirectToAction("Manage", new { projectId });
        }

        // AddGIUParticipant(@academic_id, @project_id, @role)
        [HttpPost]
        public async Task<IActionResult> AddParticipant(int projectId, int academicId, string role)
        {
            if (Deny("GIUAcademic") is { } denied) return denied;
            if (Clean(role) == null) Fail("Failed to add participant: Enter their role in the project.");
            else if (role.Trim().Length > 50) Fail("Failed to add participant: Role must be 50 characters or fewer.");
            else await RunAsync("AddGIUParticipant", "Failed to add participant", "Participant added to the project.",
                ("academic_id", academicId), ("project_id", projectId), ("role", role.Trim()));
            return RedirectToAction("Manage", new { projectId });
        }

        // AddProjectDeadline(@project_id, @deadline)
        [HttpPost]
        public async Task<IActionResult> AddDeadline(int projectId, DateTime? deadline)
        {
            if (Deny("GIUAcademic") is { } denied) return denied;
            if (deadline == null) Fail("Failed to add deadline: Choose a date.");
            else await RunAsync("AddProjectDeadline", "Failed to add deadline", "Deadline added.", ("project_id", projectId), ("deadline", deadline.Value.Date));
            return RedirectToAction("Manage", new { projectId });
        }

        // RecordResearchOutput(@project_id, @type, @title, @date, @reference, @status)
        [HttpPost]
        public async Task<IActionResult> RecordOutput(int projectId, string type, string title, DateTime? date, string? reference, string status)
        {
            if (Deny("GIUAcademic") is { } denied) return denied;
            if (Clean(title) == null || date == null || !OutputTypes.Contains(type) || !OutputStatuses.Contains(status))
                Fail("Failed to record output: Type, title, date and status are required.");
            else await RunAsync("RecordResearchOutput", "Failed to record output", "Research output recorded.",
                ("project_id", projectId), ("type", type), ("title", title.Trim()), ("date", date.Value.Date), ("reference", Clean(reference)), ("status", status));
            return RedirectToAction("Manage", new { projectId });
        }

        // LinkProjectToFunding(@project_id, @fund_id)
        [HttpPost]
        public async Task<IActionResult> LinkFunding(int projectId, int fundId)
        {
            if (Deny("GIUAcademic") is { } denied) return denied;
            await RunAsync("LinkProjectToFunding", "Failed to link funding", "Funding linked to the project.", ("project_id", projectId), ("fund_id", fundId));
            return RedirectToAction("Manage", new { projectId });
        }
    }
}
